using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.UnitTests.TestUtils;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArtemisBankingPro.UnitTests.Services;

public class ThirdPartyTransferServiceTests
{
    private const string CashierId = "cashier-1";
    private const string OriginNumber = "123456781111";
    private const string DestinationNumber = "123456782222";

    private readonly Mock<ICashierRepository> _cashier = new();
    private readonly Mock<IThirdPartyTransferRepository> _repository = new();
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly ThirdPartyTransferService _service;

    public ThirdPartyTransferServiceTests()
    {
        _service = new ThirdPartyTransferService(_cashier.Object, _repository.Object, _users.Object, _email.Object,
            NullLogger<ThirdPartyTransferService>.Instance);

        _cashier.Setup(r => r.GetActiveAccountByNumberAsync(OriginNumber))
            .ReturnsAsync(new SavingsAccountDto { Id = 1, Number = OriginNumber, UserId = "c1", Balance = 1_000m });
        _cashier.Setup(r => r.GetActiveAccountByNumberAsync(DestinationNumber))
            .ReturnsAsync(new SavingsAccountDto { Id = 2, Number = DestinationNumber, UserId = "c2", Balance = 50m });
        _repository.Setup(r => r.TransferAsync(1, 2, It.IsAny<decimal>(), CashierId, It.IsAny<DateTime>()))
            .ReturnsAsync(ThirdPartyTransferOutcome.Approved);

        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1"));
        _users.Setup(u => u.GetByIdAsync("c2")).ReturnsAsync(TestData.User("c2"));
        _users.Setup(u => u.GetFullNamesAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(new Dictionary<string, string> { ["c1"] = "María Gómez", ["c2"] = "Juan Pérez" });
    }

    // ---------------- Validaciones ----------------

    [Fact]
    public async Task CuentaOrigenVacia_EsRequerida()
    {
        var result = await _service.PrepareAsync(" ", DestinationNumber, 10m, CashierId);

        Assert.False(result.Success);
        Assert.Equal(ThirdPartyTransferService.OriginRequiredMessage, result.Error);
    }

    [Fact]
    public async Task CuentaDestinoVacia_EsRequerida()
    {
        var result = await _service.PrepareAsync(OriginNumber, null, 10m, CashierId);

        Assert.Equal(ThirdPartyTransferService.DestinationRequiredMessage, result.Error);
    }

    [Fact]
    public async Task MontoVacio_EsRequerido()
    {
        var result = await _service.PrepareAsync(OriginNumber, DestinationNumber, null, CashierId);

        Assert.Equal(ThirdPartyTransferService.AmountRequiredMessage, result.Error);
    }

    [Fact]
    public async Task CuentaOrigenInexistente_MuestraMensajeDelDocumento()
    {
        var result = await _service.PrepareAsync("000", DestinationNumber, 10m, CashierId);

        Assert.Equal("El número de cuenta origen ingresado no corresponde a una cuenta válida.", result.Error);
    }

    [Fact]
    public async Task CuentaDestinoInexistente_MuestraMensajeDelDocumento()
    {
        var result = await _service.PrepareAsync(OriginNumber, "000", 10m, CashierId);

        Assert.Equal("El número de cuenta destino ingresado no corresponde a una cuenta válida.", result.Error);
    }

    [Fact]
    public async Task MismaCuenta_NoSePermite()
    {
        var result = await _service.PrepareAsync(OriginNumber, OriginNumber, 10m, CashierId);

        Assert.Equal("La cuenta origen y la cuenta destino no pueden ser la misma.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task MontoNoPositivo_EsInvalido(int amount)
    {
        var result = await _service.PrepareAsync(OriginNumber, DestinationNumber, amount, CashierId);

        Assert.Equal("El monto de la transacción debe ser mayor que cero.", result.Error);
        _repository.Verify(r => r.RegisterRejectedAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<decimal>(),
            It.IsAny<string>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task FondosInsuficientes_RegistraRechazadaYNoCambiaBalances()
    {
        var result = await _service.PrepareAsync(OriginNumber, DestinationNumber, 1_000.01m, CashierId);

        Assert.False(result.Success);
        Assert.Equal("El monto ingresado excede el saldo disponible de la cuenta.", result.Error);
        _repository.Verify(r => r.RegisterRejectedAsync(1, DestinationNumber, 1_000.01m, CashierId, It.IsAny<DateTime>()), Times.Once);
        _repository.Verify(r => r.TransferAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<decimal>(), It.IsAny<string>(),
            It.IsAny<DateTime>()), Times.Never);
    }

    // ---------------- Confirmación ----------------

    [Fact]
    public async Task DatosValidos_DevuelveTitularesYCuentasParaConfirmar()
    {
        var result = await _service.PrepareAsync(OriginNumber, DestinationNumber, 200m, CashierId);

        Assert.True(result.Success);
        Assert.Equal("María Gómez", result.Data!.OriginHolderName);
        Assert.Equal(OriginNumber, result.Data.OriginAccountNumber);
        Assert.Equal("Juan Pérez", result.Data.DestinationHolderName);
        Assert.Equal(DestinationNumber, result.Data.DestinationAccountNumber);
        Assert.Equal(200m, result.Data.Amount);
    }

    // ---------------- Ejecución ----------------

    [Fact]
    public async Task Ejecutar_TransfiereYEnviaDosCorreosConAsuntosDelDocumento()
    {
        var sent = new List<EmailRequestDto>();
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>())).Callback<EmailRequestDto, CancellationToken>((e, _) => sent.Add(e)).Returns(Task.CompletedTask);

        var result = await _service.ExecuteAsync(OriginNumber, DestinationNumber, 200m, CashierId);

        Assert.True(result.Success);
        Assert.Null(result.Error);
        _repository.Verify(r => r.TransferAsync(1, 2, 200m, CashierId, It.IsAny<DateTime>()), Times.Once);
        Assert.Equal(2, sent.Count);
        Assert.Contains(sent, e => e.Subject == "Transacción realizada a la cuenta 2222");
        Assert.Contains(sent, e => e.Subject == "Transacción enviada desde la cuenta 1111");
        Assert.All(sent, e => Assert.DoesNotContain(OriginNumber, e.Body));
    }

    [Fact]
    public async Task Ejecutar_FalloDeUnCorreo_MantieneLaTransaccionEIndicaAdvertencia()
    {
        _email.SetupSequence(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("smtp"))
            .Returns(Task.CompletedTask);

        var result = await _service.ExecuteAsync(OriginNumber, DestinationNumber, 200m, CashierId);

        Assert.True(result.Success);
        Assert.Equal(ThirdPartyTransferService.EmailFailedMessage, result.Error);
        _email.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Ejecutar_FondosInsuficientesEnElMomento_NoNotifica()
    {
        _repository.Setup(r => r.TransferAsync(1, 2, 200m, CashierId, It.IsAny<DateTime>()))
            .ReturnsAsync(ThirdPartyTransferOutcome.InsufficientFunds);

        var result = await _service.ExecuteAsync(OriginNumber, DestinationNumber, 200m, CashierId);

        Assert.False(result.Success);
        Assert.Equal(ThirdPartyTransferService.InsufficientFundsMessage, result.Error);
        _email.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
