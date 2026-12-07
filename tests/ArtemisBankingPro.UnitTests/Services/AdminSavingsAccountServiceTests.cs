using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.UnitTests.TestUtils;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace ArtemisBankingPro.UnitTests.Services;

public class AdminSavingsAccountServiceTests
{
    private readonly Mock<ISavingsAccountManagementRepository> _repository = new();
    private readonly Mock<IUserService> _users = new();
    private readonly AdminSavingsAccountService _service;

    public AdminSavingsAccountServiceTests()
    {
        _service = new AdminSavingsAccountService(_repository.Object, _users.Object,
            NullLogger<AdminSavingsAccountService>.Instance);

        _repository.Setup(r => r.GetPagedAsync(It.IsAny<string?>(), It.IsAny<SavingsAccountStatus?>(),
                It.IsAny<AccountType?>(), It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(new PagedResultDto<SavingsAccountDto> { Page = 1, PageSize = 20, Data = [] });
        _users.Setup(u => u.GetFullNamesAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(new Dictionary<string, string>());
    }

    // ---------------- Búsqueda ----------------

    [Fact]
    public async Task Search_SinCedulaNiEstado_MuestraSoloActivas()
    {
        await _service.SearchAsync(new SavingsAccountSearchDto(), 1);

        _repository.Verify(r => r.GetPagedAsync(null, SavingsAccountStatus.Active, null, 1, 20), Times.Once);
    }

    [Fact]
    public async Task Search_ConCedulaSinEstado_MuestraTodas()
    {
        _users.Setup(u => u.GetClientByIdentificationAsync("001")).ReturnsAsync(TestData.User("c1"));
        _repository.Setup(r => r.UserHasAccountsAsync("c1")).ReturnsAsync(true);

        await _service.SearchAsync(new SavingsAccountSearchDto { Identification = "001" }, 1);

        _repository.Verify(r => r.GetPagedAsync("c1", null, null, 1, 20), Times.Once);
    }

    [Fact]
    public async Task Search_CedulaInexistente_DevuelveMensaje()
    {
        _users.Setup(u => u.GetClientByIdentificationAsync("999")).ReturnsAsync((UserDto?)null);

        var result = await _service.SearchAsync(new SavingsAccountSearchDto { Identification = "999" }, 1);

        Assert.False(result.Success);
        Assert.Equal("No existe un cliente registrado con esta cédula.", result.Error);
    }

    [Fact]
    public async Task Search_ClienteSinCuentas_DevuelveMensaje()
    {
        _users.Setup(u => u.GetClientByIdentificationAsync("001")).ReturnsAsync(TestData.User("c1"));
        _repository.Setup(r => r.UserHasAccountsAsync("c1")).ReturnsAsync(false);

        var result = await _service.SearchAsync(new SavingsAccountSearchDto { Identification = "001" }, 1);

        Assert.Equal("Este cliente no tiene cuentas de ahorro registradas.", result.Error);
    }

    // ---------------- Selección de cliente ----------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task ValidateClient_SinSeleccion_DevuelveMensaje(string? clientId)
    {
        var result = await _service.ValidateClientForAssignmentAsync(clientId);

        Assert.Equal("Debe seleccionar un cliente para continuar.", result.Error);
    }

    [Fact]
    public async Task ValidateClient_Inactivo_DevuelveMensaje()
    {
        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1", isActive: false));

        var result = await _service.ValidateClientForAssignmentAsync("c1");

        Assert.Equal("Solo se puede asignar cuentas de ahorro a clientes activos.", result.Error);
    }

    [Fact]
    public async Task ValidateClient_SinCuentaPrincipal_DevuelveMensaje()
    {
        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1"));
        _repository.Setup(r => r.HasActivePrincipalAsync("c1")).ReturnsAsync(false);

        var result = await _service.ValidateClientForAssignmentAsync("c1");

        Assert.Equal(
            "El cliente debe tener una cuenta de ahorro principal activa antes de asignarle una cuenta secundaria.",
            result.Error);
    }

    [Fact]
    public async Task ValidateClient_NoEsCliente_DevuelveNoExiste()
    {
        _users.Setup(u => u.GetByIdAsync("k1")).ReturnsAsync(TestData.User("k1", "Cajero"));

        var result = await _service.ValidateClientForAssignmentAsync("k1");

        Assert.Equal("El cliente seleccionado no existe.", result.Error);
    }

    // ---------------- Asignación ----------------

    [Fact]
    public async Task Assign_ClienteValido_CreaCuentaSecundaria()
    {
        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1"));
        _repository.Setup(r => r.HasActivePrincipalAsync("c1")).ReturnsAsync(true);
        _repository.Setup(r => r.CreateSecondaryAsync("c1", 2000m, TestData.AdminId)).ReturnsAsync("123456789");

        var result = await _service.AssignSecondaryAsync("c1", 2000m, TestData.AdminId);

        Assert.True(result.Success);
        _repository.Verify(r => r.CreateSecondaryAsync("c1", 2000m, TestData.AdminId), Times.Once);
    }

    [Fact]
    public async Task Assign_BalanceNegativo_NoCreaCuenta()
    {
        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1"));
        _repository.Setup(r => r.HasActivePrincipalAsync("c1")).ReturnsAsync(true);

        var result = await _service.AssignSecondaryAsync("c1", -1m, TestData.AdminId);

        Assert.Equal("El balance inicial no puede ser negativo.", result.Error);
        _repository.Verify(r => r.CreateSecondaryAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>()), Times.Never);
    }

    // ---------------- Cancelación ----------------

    [Fact]
    public async Task Cancel_CuentaPrincipal_EsRechazada()
    {
        _repository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.Account(1, AccountType.Principal));

        var result = await _service.CancelAsync(1, TestData.AdminId);

        Assert.Equal("Las cuentas principales no pueden ser canceladas.", result.Error);
        _repository.Verify(r => r.CancelSecondaryAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Cancel_CuentaYaCancelada_EsRechazada()
    {
        _repository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(TestData.Account(1, status: SavingsAccountStatus.Cancelled));

        var result = await _service.CancelAsync(1, TestData.AdminId);

        Assert.Equal("La cuenta seleccionada ya se encuentra cancelada.", result.Error);
    }

    [Fact]
    public async Task Cancel_CuentaInexistente_DevuelveMensaje()
    {
        _repository.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((SavingsAccountDto?)null);

        var result = await _service.CancelAsync(99, TestData.AdminId);

        Assert.Equal("La cuenta seleccionada no existe.", result.Error);
    }

    [Fact]
    public async Task Cancel_SinPrincipalParaRecibirFondos_EsRechazada()
    {
        _repository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.Account(1, balance: 500m));
        _repository.Setup(r => r.HasActivePrincipalAsync("user-1")).ReturnsAsync(false);

        var result = await _service.CancelAsync(1, TestData.AdminId);

        Assert.Equal(
            "No es posible cancelar la cuenta porque el cliente no tiene una cuenta principal activa para recibir los fondos.",
            result.Error);
        _repository.Verify(r => r.CancelSecondaryAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Cancel_SecundariaActiva_SeCancela()
    {
        _repository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.Account(1, balance: 500m));
        _repository.Setup(r => r.HasActivePrincipalAsync("user-1")).ReturnsAsync(true);

        var result = await _service.CancelAsync(1, TestData.AdminId);

        Assert.True(result.Success);
        _repository.Verify(r => r.CancelSecondaryAsync(1, TestData.AdminId), Times.Once);
    }
}
