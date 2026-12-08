using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.UnitTests.TestUtils;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArtemisBankingPro.UnitTests.Services;

public class BeneficiaryServiceTests
{
    private const string ClientId = "client-1";
    private const string OtherId = "client-2";
    private const string Number = "123456789";

    private readonly Mock<IBeneficiaryRepository> _beneficiaries = new();
    private readonly Mock<ISavingsAccountRepository> _accounts = new();
    private readonly Mock<IUserService> _users = new();
    private readonly BeneficiaryService _service;

    public BeneficiaryServiceTests()
    {
        _service = new BeneficiaryService(_beneficiaries.Object, _accounts.Object, _users.Object,
            NullLogger<BeneficiaryService>.Instance);

        _accounts.Setup(a => a.GetByNumberAsync(Number)).ReturnsAsync(new SavingsAccount
        {
            Id = 7, Number = Number, UserId = OtherId, Status = SavingsAccountStatus.Active
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Agregar_NumeroVacio_EsRequerido(string? number)
    {
        var result = await _service.AddAsync(ClientId, number);

        Assert.False(result.Success);
        Assert.Equal("El número de cuenta es requerido.", result.Error);
    }

    [Theory]
    [InlineData("12345678")]
    [InlineData("1234567890")]
    [InlineData("12345678A")]
    public async Task Agregar_NoTieneNueveDigitos_EsInvalido(string number)
    {
        var result = await _service.AddAsync(ClientId, number);

        Assert.Equal("El número de cuenta debe contener exactamente 9 dígitos.", result.Error);
    }

    [Fact]
    public async Task Agregar_CuentaInexistente_MuestraMensajeDelDocumento()
    {
        var result = await _service.AddAsync(ClientId, "987654321");

        Assert.Equal("El número de cuenta ingresado no corresponde a una cuenta válida.", result.Error);
    }

    [Fact]
    public async Task Agregar_CuentaCancelada_NoSePermite()
    {
        _accounts.Setup(a => a.GetByNumberAsync("111111111")).ReturnsAsync(new SavingsAccount
        {
            Id = 8, Number = "111111111", UserId = OtherId, Status = SavingsAccountStatus.Cancelled
        });

        var result = await _service.AddAsync(ClientId, "111111111");

        Assert.Equal("No puede agregar una cuenta cancelada como beneficiario.", result.Error);
    }

    [Fact]
    public async Task Agregar_CuentaPropia_NoSePermite()
    {
        _accounts.Setup(a => a.GetByNumberAsync("222222222")).ReturnsAsync(new SavingsAccount
        {
            Id = 9, Number = "222222222", UserId = ClientId, Status = SavingsAccountStatus.Active
        });

        var result = await _service.AddAsync(ClientId, "222222222");

        Assert.Equal(
            "No puede agregar una cuenta propia como beneficiario. Utilice la opción Transferencia para mover fondos entre sus cuentas.",
            result.Error);
    }

    [Fact]
    public async Task Agregar_YaRegistrada_NoSePermite()
    {
        _beneficiaries.Setup(b => b.ExistsAsync(ClientId, 7)).ReturnsAsync(true);

        var result = await _service.AddAsync(ClientId, Number);

        Assert.Equal("Esta cuenta ya se encuentra registrada como beneficiario.", result.Error);
        _beneficiaries.Verify(b => b.AddAsync(It.IsAny<Beneficiary>()), Times.Never);
    }

    [Fact]
    public async Task Agregar_DatosValidos_RegistraLaRelacionConElClienteAutenticado()
    {
        var result = await _service.AddAsync(ClientId, $" {Number} ");

        Assert.True(result.Success);
        Assert.Equal("Beneficiario agregado correctamente.", result.Message);
        _beneficiaries.Verify(b => b.AddAsync(It.Is<Beneficiary>(x => x.UserId == ClientId && x.SavingsAccountId == 7)), Times.Once);
    }

    [Fact]
    public async Task Listar_MuestraSoloCuentasActivasConNombreYApellidoDelPropietario()
    {
        _beneficiaries.Setup(b => b.GetByUserAsync(ClientId)).ReturnsAsync(
        [
            new Beneficiary { Id = 1, UserId = ClientId, SavingsAccount = new SavingsAccount { Number = Number, UserId = OtherId, Status = SavingsAccountStatus.Active } },
            new Beneficiary { Id = 2, UserId = ClientId, SavingsAccount = new SavingsAccount { Number = "333333333", UserId = OtherId, Status = SavingsAccountStatus.Cancelled } }
        ]);
        var owner = TestData.User(OtherId);
        owner.FirstName = "Juan";
        owner.LastName = "Pérez";
        _users.Setup(u => u.GetByIdAsync(OtherId)).ReturnsAsync(owner);

        var list = await _service.GetBeneficiariesAsync(ClientId);

        var item = Assert.Single(list);
        Assert.Equal(1, item.Id);
        Assert.Equal("Juan", item.FirstName);
        Assert.Equal("Pérez", item.LastName);
        Assert.Equal(Number, item.AccountNumber);
    }

    [Fact]
    public async Task Eliminar_BeneficiarioPropio_EliminaSoloLaRelacion()
    {
        var beneficiary = new Beneficiary { Id = 5, UserId = ClientId, SavingsAccountId = 7 };
        _beneficiaries.Setup(b => b.GetByIdAsync(5)).ReturnsAsync(beneficiary);

        var result = await _service.RemoveAsync(ClientId, 5);

        Assert.True(result.Success);
        Assert.Equal("Beneficiario eliminado correctamente.", result.Message);
        _beneficiaries.Verify(b => b.DeleteAsync(beneficiary), Times.Once);
    }

    [Fact]
    public async Task Eliminar_BeneficiarioDeOtroCliente_NoSePermite()
    {
        _beneficiaries.Setup(b => b.GetByIdAsync(5)).ReturnsAsync(new Beneficiary { Id = 5, UserId = OtherId });

        var result = await _service.RemoveAsync(ClientId, 5);

        Assert.False(result.Success);
        _beneficiaries.Verify(b => b.DeleteAsync(It.IsAny<Beneficiary>()), Times.Never);
    }
}
