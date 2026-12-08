using ArtemisBankingPro.Core.Application.Dtos.Cashier;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.UnitTests.TestUtils;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArtemisBankingPro.UnitTests.Services;

public class CashierServiceTests
{
    private const string CashierId = "cashier-1";
    private const string Number = "123456789";

    private readonly Mock<ICashierRepository> _repository = new();
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly CashierService _service;

    public CashierServiceTests()
    {
        _service = new CashierService(_repository.Object, _users.Object, _email.Object,
            NullLogger<CashierService>.Instance);

        _repository.Setup(r => r.GetActiveAccountByNumberAsync(Number))
            .ReturnsAsync(new SavingsAccountDto { Id = 3, Number = Number, UserId = "c1", Balance = 1_000m });
        _repository.Setup(r => r.DepositAsync(3, It.IsAny<decimal>(), CashierId, It.IsAny<DateTime>())).ReturnsAsync(true);
        _repository.Setup(r => r.WithdrawAsync(3, It.IsAny<decimal>(), CashierId, It.IsAny<DateTime>()))
            .ReturnsAsync(WithdrawalOutcome.Approved);

        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1"));
        _users.Setup(u => u.GetFullNamesAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(new Dictionary<string, string> { ["c1"] = "María Gómez" });
    }

    // ---------------- Indicadores ----------------

    [Fact]
    public async Task Indicadores_SeConsultanSoloParaElCajeroYLaFechaDeHoy()
    {
        _repository.Setup(r => r.GetIndicatorsAsync(CashierId, DateTime.Today))
            .ReturnsAsync(new CashierIndicatorsDto { TransactionsToday = 5, PaymentsToday = 2, DepositsToday = 2, WithdrawalsToday = 1 });

        var result = await _service.GetIndicatorsAsync(CashierId);

        Assert.Equal(5, result.TransactionsToday);
        _repository.Verify(r => r.GetIndicatorsAsync(CashierId, DateTime.Today), Times.Once);
    }

    // ---------------- Depósito: validaciones ----------------

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Deposito_CuentaVacia_EsRequerida(string? account)
    {
        var result = await _service.PrepareDepositAsync(account, 100m);

        Assert.Equal("El número de cuenta destino es requerido.", result.Error);
    }

    [Fact]
    public async Task Deposito_MontoVacio_EsRequerido()
    {
        var result = await _service.PrepareDepositAsync(Number, null);

        Assert.Equal("El monto a depositar es requerido.", result.Error);
    }

    [Fact]
    public async Task Deposito_CuentaInexistenteOInactiva_DevuelveMensajeDelDocumento()
    {
        _repository.Setup(r => r.GetActiveAccountByNumberAsync("000000000")).ReturnsAsync((SavingsAccountDto?)null);

        var result = await _service.PrepareDepositAsync("000000000", 100m);

        Assert.Equal("El número de cuenta ingresado no corresponde a una cuenta válida.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task Deposito_MontoNoPositivo_DevuelveMensajeDelDocumento(double amount)
    {
        var result = await _service.PrepareDepositAsync(Number, (decimal)amount);

        Assert.Equal("El monto a depositar debe ser mayor que cero.", result.Error);
    }

    [Fact]
    public async Task Deposito_Valido_MuestraTitularCuentaYMonto()
    {
        var result = await _service.PrepareDepositAsync($" {Number} ", 250m);

        Assert.True(result.Success);
        Assert.Equal("María Gómez", result.Data!.HolderName);
        Assert.Equal(Number, result.Data.AccountNumber);
        Assert.Equal(250m, result.Data.Amount);
        _repository.Verify(r => r.DepositAsync(It.IsAny<int>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<DateTime>()), Times.Never);
    }

    // ---------------- Depósito: ejecución ----------------

    [Fact]
    public async Task Deposito_Confirmado_AcreditaYNotificaAlTitular()
    {
        var result = await _service.DepositAsync(Number, 250m, CashierId);

        Assert.True(result.Success);
        Assert.Null(result.Error);
        _repository.Verify(r => r.DepositAsync(3, 250m, CashierId, It.IsAny<DateTime>()), Times.Once);
        _email.Verify(e => e.SendAsync(It.Is<EmailRequestDto>(m =>
            m.Subject == "Depósito realizado a su cuenta 6789" && m.Body.Contains("250.00") && m.Body.Contains("6789")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Deposito_FallaElCorreo_NoSeRevierte()
    {
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP caído"));

        var result = await _service.DepositAsync(Number, 250m, CashierId);

        Assert.True(result.Success);
        Assert.Equal(CashierService.DepositEmailFailedMessage, result.Error);
        _repository.Verify(r => r.DepositAsync(3, 250m, CashierId, It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task Deposito_CuentaYaNoActivaAlConfirmar_NoSeEjecuta()
    {
        _repository.Setup(r => r.DepositAsync(3, It.IsAny<decimal>(), CashierId, It.IsAny<DateTime>())).ReturnsAsync(false);

        var result = await _service.DepositAsync(Number, 250m, CashierId);

        Assert.False(result.Success);
        Assert.Equal(CashierService.InvalidAccountMessage, result.Error);
        _email.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------------- Retiro: validaciones ----------------

    [Fact]
    public async Task Retiro_CuentaVacia_EsRequerida()
    {
        var result = await _service.PrepareWithdrawalAsync(null, 100m, CashierId);

        Assert.Equal("El número de cuenta origen es requerido.", result.Error);
    }

    [Fact]
    public async Task Retiro_MontoVacio_EsRequerido()
    {
        var result = await _service.PrepareWithdrawalAsync(Number, null, CashierId);

        Assert.Equal("El monto a retirar es requerido.", result.Error);
    }

    [Fact]
    public async Task Retiro_CuentaInvalida_DevuelveMensajeDelDocumento()
    {
        _repository.Setup(r => r.GetActiveAccountByNumberAsync("000000000")).ReturnsAsync((SavingsAccountDto?)null);

        var result = await _service.PrepareWithdrawalAsync("000000000", 100m, CashierId);

        Assert.Equal("El número de cuenta ingresado no corresponde a una cuenta válida.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Retiro_MontoNoPositivo_DevuelveMensajeDelDocumento(double amount)
    {
        var result = await _service.PrepareWithdrawalAsync(Number, (decimal)amount, CashierId);

        Assert.Equal("El monto a retirar debe ser mayor que cero.", result.Error);
    }

    [Fact]
    public async Task Retiro_FondosInsuficientes_RegistraElIntentoRechazadoSinMoverBalance()
    {
        var result = await _service.PrepareWithdrawalAsync(Number, 1_000.01m, CashierId);

        Assert.False(result.Success);
        Assert.Equal("El monto ingresado excede el saldo disponible de la cuenta.", result.Error);
        _repository.Verify(r => r.RegisterRejectedWithdrawalAsync(3, 1_000.01m, CashierId, It.IsAny<DateTime>()), Times.Once);
        _repository.Verify(r => r.WithdrawAsync(It.IsAny<int>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task Retiro_MontoIgualAlSaldo_EsValido()
    {
        var result = await _service.PrepareWithdrawalAsync(Number, 1_000m, CashierId);

        Assert.True(result.Success);
        Assert.Equal("María Gómez", result.Data!.HolderName);
        _repository.Verify(r => r.RegisterRejectedWithdrawalAsync(It.IsAny<int>(), It.IsAny<decimal>(),
            It.IsAny<string>(), It.IsAny<DateTime>()), Times.Never);
    }

    // ---------------- Retiro: ejecución ----------------

    [Fact]
    public async Task Retiro_Confirmado_DebitaYNotificaAlTitular()
    {
        var result = await _service.WithdrawAsync(Number, 400m, CashierId);

        Assert.True(result.Success);
        _repository.Verify(r => r.WithdrawAsync(3, 400m, CashierId, It.IsAny<DateTime>()), Times.Once);
        _email.Verify(e => e.SendAsync(It.Is<EmailRequestDto>(m =>
            m.Subject == "Retiro realizado desde su cuenta 6789" && m.Body.Contains("400.00")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Retiro_FallaElCorreo_NoSeRevierte()
    {
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        var result = await _service.WithdrawAsync(Number, 400m, CashierId);

        Assert.True(result.Success);
        Assert.Equal(CashierService.WithdrawalEmailFailedMessage, result.Error);
    }

    [Fact]
    public async Task Retiro_FondosInsuficientesAlConfirmar_DevuelveMensajeYNoNotifica()
    {
        _repository.Setup(r => r.WithdrawAsync(3, It.IsAny<decimal>(), CashierId, It.IsAny<DateTime>()))
            .ReturnsAsync(WithdrawalOutcome.InsufficientFunds);

        var result = await _service.WithdrawAsync(Number, 400m, CashierId);

        Assert.False(result.Success);
        Assert.Equal(CashierService.InsufficientFundsMessage, result.Error);
        _email.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Retiro_CuentaYaNoActivaAlConfirmar_DevuelveCuentaInvalida()
    {
        _repository.Setup(r => r.WithdrawAsync(3, It.IsAny<decimal>(), CashierId, It.IsAny<DateTime>()))
            .ReturnsAsync(WithdrawalOutcome.AccountNotAvailable);

        var result = await _service.WithdrawAsync(Number, 400m, CashierId);

        Assert.Equal(CashierService.InvalidAccountMessage, result.Error);
    }
}
