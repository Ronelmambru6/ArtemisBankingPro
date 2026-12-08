using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.OwnTransfer;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.UnitTests.TestUtils;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArtemisBankingPro.UnitTests.Services;

public class OwnTransferServiceTests
{
    private const string ClientId = "client-1";

    private readonly Mock<IOwnTransferRepository> _repository = new();
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly OwnTransferService _service;

    private readonly OwnTransferAccountDto _origin = new()
    {
        Id = 1, Number = "100000001", UserId = ClientId, Balance = 1_000m, Status = SavingsAccountStatus.Active
    };

    private readonly OwnTransferAccountDto _destination = new()
    {
        Id = 2, Number = "100000002", UserId = ClientId, Balance = 50m, Status = SavingsAccountStatus.Active
    };

    public OwnTransferServiceTests()
    {
        _service = new OwnTransferService(_repository.Object, _users.Object, _email.Object,
            NullLogger<OwnTransferService>.Instance);

        _repository.Setup(r => r.GetActiveAccountsAsync(ClientId)).ReturnsAsync(() => [_origin, _destination]);
        _repository.Setup(r => r.GetAccountAsync(1)).ReturnsAsync(() => _origin);
        _repository.Setup(r => r.GetAccountAsync(2)).ReturnsAsync(() => _destination);
        _repository.Setup(r => r.TransferAsync(1, 2, It.IsAny<decimal>(), ClientId, It.IsAny<DateTime>()))
            .ReturnsAsync(OwnTransferOutcome.Approved);
        _users.Setup(u => u.GetByIdAsync(ClientId)).ReturnsAsync(TestData.User(ClientId));
    }

    [Fact]
    public async Task MenosDeDosCuentasActivas_MuestraMensajeDelDocumento()
    {
        _repository.Setup(r => r.GetActiveAccountsAsync(ClientId)).ReturnsAsync(() => [_origin]);

        var result = await _service.PrepareAsync(ClientId, 1, 2, 10m);

        Assert.Equal(
            "Debe tener al menos dos cuentas de ahorro activas para realizar una transferencia entre cuentas.",
            result.Error);
    }

    [Fact]
    public async Task OrigenRequerido()
    {
        var result = await _service.PrepareAsync(ClientId, null, 2, 10m);
        Assert.Equal(OwnTransferService.OriginRequiredMessage, result.Error);
    }

    [Fact]
    public async Task DestinoRequerido()
    {
        var result = await _service.PrepareAsync(ClientId, 1, null, 10m);
        Assert.Equal(OwnTransferService.DestinationRequiredMessage, result.Error);
    }

    [Fact]
    public async Task MontoRequerido()
    {
        var result = await _service.PrepareAsync(ClientId, 1, 2, null);
        Assert.Equal(OwnTransferService.AmountRequiredMessage, result.Error);
    }

    [Fact]
    public async Task CuentaDeOtroCliente_NoEsValida()
    {
        _destination.UserId = "otro";
        var result = await _service.PrepareAsync(ClientId, 1, 2, 10m);
        Assert.Equal(OwnTransferService.InvalidAccountMessage, result.Error);
    }

    [Fact]
    public async Task MismaCuenta_NoSePermite()
    {
        var result = await _service.PrepareAsync(ClientId, 1, 1, 10m);
        Assert.Equal("La cuenta de origen y la cuenta de destino no pueden ser la misma.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task MontoNoPositivo_EsInvalido(int amount)
    {
        var result = await _service.PrepareAsync(ClientId, 1, 2, amount);
        Assert.Equal("El monto a transferir debe ser mayor que cero.", result.Error);
    }

    [Fact]
    public async Task FondosInsuficientes_RegistraRechazadaYNoTransfiere()
    {
        var result = await _service.PrepareAsync(ClientId, 1, 2, 1_000.01m);

        Assert.False(result.Success);
        Assert.Equal("No dispone del monto requerido en la cuenta seleccionada.", result.Error);
        _repository.Verify(r => r.RegisterRejectedAsync(1, "100000002", 1_000.01m, ClientId, It.IsAny<DateTime>()), Times.Once);
        _repository.Verify(r => r.TransferAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<decimal>(), It.IsAny<string>(),
            It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task DatosValidos_DevuelveConfirmacion()
    {
        var result = await _service.PrepareAsync(ClientId, 1, 2, 200m);

        Assert.True(result.Success);
        Assert.Equal("100000001", result.Data!.OriginAccountNumber);
        Assert.Equal("100000002", result.Data.DestinationAccountNumber);
        Assert.Equal(200m, result.Data.Amount);
    }

    [Fact]
    public async Task Ejecutar_TransfiereYEnviaUnCorreoSinNumerosCompletos()
    {
        EmailRequestDto? sent = null;
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>())).Callback<EmailRequestDto, CancellationToken>((e, _) => sent = e).Returns(Task.CompletedTask);

        var result = await _service.ExecuteAsync(ClientId, 1, 2, 200m);

        Assert.True(result.Success);
        Assert.Null(result.Error);
        _repository.Verify(r => r.TransferAsync(1, 2, 200m, ClientId, It.IsAny<DateTime>()), Times.Once);
        Assert.Equal("Transferencia entre cuentas realizada", sent!.Subject);
        Assert.Contains("0001", sent.Body);
        Assert.Contains("0002", sent.Body);
        Assert.DoesNotContain("100000001", sent.Body);
    }

    [Fact]
    public async Task Ejecutar_FalloDelCorreo_MantieneLaTransferenciaYAvisa()
    {
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("smtp"));

        var result = await _service.ExecuteAsync(ClientId, 1, 2, 200m);

        Assert.True(result.Success);
        Assert.Equal(OwnTransferService.EmailFailedMessage, result.Error);
    }
}
