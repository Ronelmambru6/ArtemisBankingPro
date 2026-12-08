using ArtemisBankingPro.Core.Application.Dtos.CashAdvance;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.UnitTests.TestUtils;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArtemisBankingPro.UnitTests.Services;

public class CashAdvanceServiceTests
{
    private const string ClientId = "client-1";

    private readonly Mock<ICashAdvanceRepository> _repository = new();
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly CashAdvanceService _service;

    private CashAdvanceCardDto _card = new()
    {
        Id = 1, Number = "4111111111111234", UserId = ClientId, CreditLimit = 500m, Debt = 0m,
        ExpirationDate = DateTime.Now.AddYears(2), Status = CreditCardStatus.Active
    };

    private CashAdvanceAccountDto _account = new()
    {
        Id = 2, Number = "123456789", UserId = ClientId, Balance = 10m, Status = SavingsAccountStatus.Active
    };

    public CashAdvanceServiceTests()
    {
        _service = new CashAdvanceService(_repository.Object, _users.Object, _email.Object,
            NullLogger<CashAdvanceService>.Instance);

        _repository.Setup(r => r.GetCardAsync(1)).ReturnsAsync(() => _card);
        _repository.Setup(r => r.GetAccountAsync(2)).ReturnsAsync(() => _account);
        _repository.Setup(r => r.ProcessAsync(1, 2, It.IsAny<decimal>(), It.IsAny<decimal>(), ClientId, It.IsAny<DateTime>()))
            .ReturnsAsync(CashAdvanceOutcome.Approved);
        _users.Setup(u => u.GetByIdAsync(ClientId)).ReturnsAsync(TestData.User(ClientId));
    }

    [Theory]
    [InlineData(100, 6.25)]
    [InlineData(200, 12.50)]
    [InlineData(0.01, 0.00)]
    public void Interes_Es6Punto25PorCiento(double amount, double expected) =>
        Assert.Equal((decimal)expected, CashAdvanceService.CalculateInterest((decimal)amount));

    [Fact]
    public async Task TarjetaRequerida()
    {
        var result = await _service.RequestAsync(ClientId, null, 2, 100m);
        Assert.Equal(CashAdvanceService.CardRequiredMessage, result.Error);
    }

    [Fact]
    public async Task CuentaRequerida()
    {
        var result = await _service.RequestAsync(ClientId, 1, null, 100m);
        Assert.Equal(CashAdvanceService.AccountRequiredMessage, result.Error);
    }

    [Fact]
    public async Task MontoRequerido()
    {
        var result = await _service.RequestAsync(ClientId, 1, 2, null);
        Assert.Equal(CashAdvanceService.AmountRequiredMessage, result.Error);
    }

    [Fact]
    public async Task TarjetaDeOtroCliente_NoEsValida()
    {
        _card.UserId = "otro";
        var result = await _service.RequestAsync(ClientId, 1, 2, 100m);
        Assert.Equal(CashAdvanceService.InvalidCardMessage, result.Error);
    }

    [Fact]
    public async Task TarjetaInactiva_MuestraMensajeDelDocumento()
    {
        _card.Status = CreditCardStatus.Cancelled;
        var result = await _service.RequestAsync(ClientId, 1, 2, 100m);
        Assert.Equal("La tarjeta seleccionada no se encuentra activa.", result.Error);
    }

    [Fact]
    public async Task TarjetaVencida_MuestraMensajeDelDocumento()
    {
        _card.ExpirationDate = DateTime.Now.AddDays(-1);
        var result = await _service.RequestAsync(ClientId, 1, 2, 100m);
        Assert.Equal("La tarjeta seleccionada se encuentra vencida.", result.Error);
    }

    [Fact]
    public async Task CuentaDeOtroCliente_NoEsValida()
    {
        _account.UserId = "otro";
        var result = await _service.RequestAsync(ClientId, 1, 2, 100m);
        Assert.Equal(CashAdvanceService.InvalidAccountMessage, result.Error);
    }

    [Fact]
    public async Task CuentaInactiva_MuestraMensajeDelDocumento()
    {
        _account.Status = SavingsAccountStatus.Cancelled;
        var result = await _service.RequestAsync(ClientId, 1, 2, 100m);
        Assert.Equal("La cuenta de ahorro seleccionada no se encuentra activa.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task MontoNoPositivo_EsInvalido(int amount)
    {
        var result = await _service.RequestAsync(ClientId, 1, 2, amount);
        Assert.Equal("El monto del avance debe ser mayor que cero.", result.Error);
        _repository.Verify(r => r.ProcessAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<decimal>(), It.IsAny<decimal>(),
            It.IsAny<string>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task CreditoInsuficiente_SeRechazaConMensajeDelDocumento()
    {
        // Límite 500, deuda 300 → disponible 200; avance de 200 + 12.50 de interés = 212.50 > 200.
        _repository.Setup(r => r.ProcessAsync(1, 2, 200m, 212.50m, ClientId, It.IsAny<DateTime>()))
            .ReturnsAsync(CashAdvanceOutcome.InsufficientCredit);

        var result = await _service.RequestAsync(ClientId, 1, 2, 200m);

        Assert.False(result.Success);
        Assert.Equal("El avance solicitado excede el crédito disponible de la tarjeta seleccionada.", result.Error);
        _email.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AvanceAprobado_AcreditaMontoYCargaMontoMasInteres()
    {
        EmailRequestDto? sent = null;
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>())).Callback<EmailRequestDto, CancellationToken>((e, _) => sent = e).Returns(Task.CompletedTask);

        var result = await _service.RequestAsync(ClientId, 1, 2, 100m);

        Assert.True(result.Success);
        Assert.Null(result.Error);
        _repository.Verify(r => r.ProcessAsync(1, 2, 100m, 106.25m, ClientId, It.IsAny<DateTime>()), Times.Once);
        Assert.Equal("Avance de efectivo desde la tarjeta 1234", sent!.Subject);
        Assert.Contains("106.25", sent.Body);
        Assert.DoesNotContain(_card.Number, sent.Body);
    }

    [Fact]
    public async Task FalloDelCorreo_MantieneElAvanceYAvisa()
    {
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("smtp"));

        var result = await _service.RequestAsync(ClientId, 1, 2, 100m);

        Assert.True(result.Success);
        Assert.Equal(CashAdvanceService.EmailFailedMessage, result.Error);
    }
}
