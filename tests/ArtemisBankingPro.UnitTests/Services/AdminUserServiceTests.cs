using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.UnitTests.TestUtils;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace ArtemisBankingPro.UnitTests.Services;

public class AdminUserServiceTests
{
    private const string ActivationUrl = "https://localhost/Login/ActivateAccount";

    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IPrincipalAccountRepository> _accounts = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly AdminUserService _service;

    public AdminUserServiceTests()
    {
        _service = new AdminUserService(_users.Object, _accounts.Object, _email.Object,
            NullLogger<AdminUserService>.Instance);

        _users.Setup(u => u.CreateAsync(It.IsAny<CreateUserDto>()))
            .ReturnsAsync(OperationResultDto<string>.Ok("new-user"));
        _users.Setup(u => u.CreateActivationTokenAsync("new-user")).ReturnsAsync("token/123");
    }

    private static CreateUserDto NewUser(string role, decimal? initialAmount = null) => new()
    {
        FirstName = "Ana",
        LastName = "Pérez",
        Identification = "00100000050",
        Email = "ana@test.com",
        UserName = "ana",
        Password = "123Pa$$word!",
        Role = role,
        InitialAmount = initialAmount
    };

    // ---------------- Crear ----------------

    [Fact]
    public async Task Create_Cliente_CreaCuentaPrincipalConMontoInicialYEnviaActivacion()
    {
        var result = await _service.CreateAsync(NewUser("Cliente", 5000m), TestData.AdminId, ActivationUrl);

        Assert.True(result.Success);
        Assert.Null(result.Error);
        _accounts.Verify(a => a.CreatePrincipalAccountAsync("new-user", 5000m, TestData.AdminId), Times.Once);
        _email.Verify(e => e.SendAsync(It.Is<EmailRequestDto>(m =>
            m.To == "ana@test.com" && m.Subject == "Activación de cuenta"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_ClienteSinMontoInicial_UsaCero()
    {
        await _service.CreateAsync(NewUser("Cliente"), TestData.AdminId, ActivationUrl);

        _accounts.Verify(a => a.CreatePrincipalAccountAsync("new-user", 0m, TestData.AdminId), Times.Once);
    }

    [Theory]
    [InlineData("Administrador")]
    [InlineData("Cajero")]
    public async Task Create_NoCliente_NoCreaCuentaPrincipal(string role)
    {
        var result = await _service.CreateAsync(NewUser(role, 1000m), TestData.AdminId, ActivationUrl);

        Assert.True(result.Success);
        _accounts.Verify(a => a.CreatePrincipalAccountAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Create_EnlaceDeActivacionIncluyeTokenEscapado()
    {
        EmailRequestDto? sent = null;
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .Callback<EmailRequestDto, CancellationToken>((m, _) => sent = m)
            .Returns(Task.CompletedTask);

        await _service.CreateAsync(NewUser("Cajero"), TestData.AdminId, ActivationUrl);

        Assert.NotNull(sent);
        Assert.Contains($"{ActivationUrl}?token=token%2F123", sent!.Body);
    }

    [Fact]
    public async Task Create_SiIdentityFalla_DevuelveErrorYNoContinua()
    {
        _users.Setup(u => u.CreateAsync(It.IsAny<CreateUserDto>()))
            .ReturnsAsync(OperationResultDto<string>.Fail("Ya existe un usuario registrado con esta cédula."));

        var result = await _service.CreateAsync(NewUser("Cliente"), TestData.AdminId, ActivationUrl);

        Assert.False(result.Success);
        Assert.Equal("Ya existe un usuario registrado con esta cédula.", result.Error);
        _accounts.VerifyNoOtherCalls();
        _email.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Create_SiFallaLaCuentaPrincipal_EliminaElUsuario()
    {
        _accounts.Setup(a => a.CreatePrincipalAccountAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("db error"));

        var result = await _service.CreateAsync(NewUser("Cliente"), TestData.AdminId, ActivationUrl);

        Assert.False(result.Success);
        Assert.Equal(AdminUserService.AccountCreationFailedMessage, result.Error);
        _users.Verify(u => u.DeleteAsync("new-user"), Times.Once);
        _email.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Create_SiFallaElCorreo_ElUsuarioQuedaCreadoConAdvertencia()
    {
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("smtp down"));

        var result = await _service.CreateAsync(NewUser("Cajero"), TestData.AdminId, ActivationUrl);

        Assert.True(result.Success);
        Assert.Equal("No fue posible enviar el correo de activación. Intente nuevamente más tarde.", result.Error);
        _users.Verify(u => u.DeleteAsync(It.IsAny<string>()), Times.Never);
    }

    // ---------------- Editar ----------------

    [Fact]
    public async Task Update_PropiaCuenta_EsRechazado()
    {
        var result = await _service.UpdateAsync(new UpdateUserDto { Id = TestData.AdminId }, TestData.AdminId);

        Assert.False(result.Success);
        Assert.Equal("No puede editar su propia cuenta desde este módulo.", result.Error);
        _users.Verify(u => u.UpdateAsync(It.IsAny<UpdateUserDto>()), Times.Never);
    }

    [Fact]
    public async Task Update_UsuarioInexistente_DevuelveMensaje()
    {
        _users.Setup(u => u.GetByIdAsync("x")).ReturnsAsync((UserDto?)null);

        var result = await _service.UpdateAsync(new UpdateUserDto { Id = "x" }, TestData.AdminId);

        Assert.Equal("El usuario seleccionado no existe.", result.Error);
    }

    [Fact]
    public async Task Update_ClienteConMontoAdicional_LoSumaALaCuentaPrincipal()
    {
        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1", "Cliente"));
        _users.Setup(u => u.UpdateAsync(It.IsAny<UpdateUserDto>())).ReturnsAsync(OperationResultDto.Ok());
        _accounts.Setup(a => a.AddToPrincipalAccountAsync("c1", 12000m, TestData.AdminId)).ReturnsAsync(true);

        var result = await _service.UpdateAsync(new UpdateUserDto { Id = "c1", AdditionalAmount = 12000m }, TestData.AdminId);

        Assert.True(result.Success);
        _accounts.Verify(a => a.AddToPrincipalAccountAsync("c1", 12000m, TestData.AdminId), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task Update_ClienteSinMontoAdicional_NoModificaBalance(int? amount)
    {
        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1", "Cliente"));
        _users.Setup(u => u.UpdateAsync(It.IsAny<UpdateUserDto>())).ReturnsAsync(OperationResultDto.Ok());

        await _service.UpdateAsync(new UpdateUserDto { Id = "c1", AdditionalAmount = amount }, TestData.AdminId);

        _accounts.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Update_CajeroConMontoAdicional_NoModificaBalance()
    {
        _users.Setup(u => u.GetByIdAsync("k1")).ReturnsAsync(TestData.User("k1", "Cajero"));
        _users.Setup(u => u.UpdateAsync(It.IsAny<UpdateUserDto>())).ReturnsAsync(OperationResultDto.Ok());

        await _service.UpdateAsync(new UpdateUserDto { Id = "k1", AdditionalAmount = 500m }, TestData.AdminId);

        _accounts.VerifyNoOtherCalls();
    }

    // ---------------- Estado ----------------

    [Fact]
    public async Task ChangeStatus_PropiaCuenta_EsRechazado()
    {
        var result = await _service.ChangeStatusAsync(TestData.AdminId, TestData.AdminId);

        Assert.Equal("No puede modificar el estado de su propia cuenta.", result.Error);
        _users.Verify(u => u.SetActiveAsync(It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ChangeStatus_InvierteElEstadoActual(bool isActive, bool expected)
    {
        _users.Setup(u => u.GetByIdAsync("u1")).ReturnsAsync(TestData.User("u1", "Cajero", isActive));
        _users.Setup(u => u.SetActiveAsync("u1", expected)).ReturnsAsync(OperationResultDto.Ok());

        var result = await _service.ChangeStatusAsync("u1", TestData.AdminId);

        Assert.True(result.Success);
        _users.Verify(u => u.SetActiveAsync("u1", expected), Times.Once);
    }

    [Fact]
    public async Task GetForEdit_UsuarioComercio_NoSeAdministra()
    {
        _users.Setup(u => u.GetByIdAsync("m1")).ReturnsAsync(TestData.User("m1", "Comercio"));

        var result = await _service.GetForEditAsync("m1", TestData.AdminId);

        Assert.False(result.Success);
        Assert.Equal("El usuario seleccionado no existe.", result.Error);
    }
}
