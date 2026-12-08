using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.UnitTests.TestUtils;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArtemisBankingPro.UnitTests.Services;

public class AdminCreditCardServiceTests
{
    private readonly Mock<ICreditCardManagementRepository> _cards = new();
    private readonly Mock<ISavingsAccountManagementRepository> _accounts = new();
    private readonly Mock<IDashboardRepository> _dashboard = new();
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly AdminCreditCardService _service;

    public AdminCreditCardServiceTests()
    {
        _service = new AdminCreditCardService(_cards.Object, _accounts.Object, _dashboard.Object, _users.Object,
            _email.Object, NullLogger<AdminCreditCardService>.Instance);

        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1"));
        _users.Setup(u => u.GetFullNamesAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(new Dictionary<string, string>());
        _cards.Setup(r => r.GetPagedAsync(It.IsAny<string?>(), It.IsAny<CreditCardStatus?>(), It.IsAny<bool>(),
                It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(new PagedResultDto<CreditCardListItemDto> { Page = 1, PageSize = 20, Data = [] });
        _cards.Setup(r => r.CreateAsync(It.IsAny<NewCreditCardDto>()))
            .ReturnsAsync(new CreditCardCreatedDto { Id = 1, LastFourDigits = "4321", ExpirationDate = DateTime.Now.AddYears(3) });
    }

    private static CreditCardListItemDto Card(
        CreditCardStatus status = CreditCardStatus.Active, decimal limit = 10_000m, decimal debt = 0m) => new()
    {
        Id = 7, UserId = "c1", LastFourDigits = "4321", CreditLimit = limit, Debt = debt,
        ExpirationDate = DateTime.Now.AddYears(3), Status = status
    };

    // ---------------- Búsqueda ----------------

    [Fact]
    public async Task Search_SinCedulaNiEstado_MuestraSoloActivas()
    {
        await _service.SearchAsync(new CreditCardSearchDto(), 1);

        _cards.Verify(r => r.GetPagedAsync(null, CreditCardStatus.Active, false, 1, 20), Times.Once);
    }

    [Fact]
    public async Task Search_ConCedulaSinEstado_MuestraTodasConActivasPrimero()
    {
        _users.Setup(u => u.GetClientByIdentificationAsync("001")).ReturnsAsync(TestData.User("c1"));
        _cards.Setup(r => r.UserHasCardsAsync("c1")).ReturnsAsync(true);

        await _service.SearchAsync(new CreditCardSearchDto { Identification = "001" }, 1);

        _cards.Verify(r => r.GetPagedAsync("c1", null, true, 1, 20), Times.Once);
    }

    [Fact]
    public async Task Search_CedulaInexistente_DevuelveMensajeDelDocumento()
    {
        _users.Setup(u => u.GetClientByIdentificationAsync("999")).ReturnsAsync((UserDto?)null);

        var result = await _service.SearchAsync(new CreditCardSearchDto { Identification = "999" }, 1);

        Assert.Equal("No existe un cliente registrado con esta cédula.", result.Error);
    }

    [Fact]
    public async Task Search_ClienteSinTarjetas_DevuelveMensajeDelDocumento()
    {
        _users.Setup(u => u.GetClientByIdentificationAsync("001")).ReturnsAsync(TestData.User("c1"));
        _cards.Setup(r => r.UserHasCardsAsync("c1")).ReturnsAsync(false);

        var result = await _service.SearchAsync(new CreditCardSearchDto { Identification = "001" }, 1);

        Assert.Equal("Este cliente no tiene tarjetas de crédito registradas.", result.Error);
    }

    [Theory]
    [InlineData("Canceladas", CreditCardStatus.Cancelled)]
    [InlineData("Activas", CreditCardStatus.Active)]
    public async Task Search_FiltraPorEstado(string filter, CreditCardStatus expected)
    {
        await _service.SearchAsync(new CreditCardSearchDto { Status = filter }, 1);

        _cards.Verify(r => r.GetPagedAsync(null, expected, false, 1, 20), Times.Once);
    }

    // ---------------- Selección de cliente y asignación ----------------

    [Fact]
    public async Task ValidarCliente_SinSeleccion_PideSeleccionar()
    {
        var result = await _service.ValidateClientForAssignmentAsync(" ");

        Assert.Equal("Debe seleccionar un cliente para continuar.", result.Error);
    }

    [Fact]
    public async Task ValidarCliente_Inactivo_DevuelveMensajeDelDocumento()
    {
        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1", isActive: false));

        var result = await _service.ValidateClientForAssignmentAsync("c1");

        Assert.Equal("Solo se puede asignar tarjetas de crédito a clientes activos.", result.Error);
    }

    [Fact]
    public async Task ValidarCliente_NoEsCliente_SeTrataComoInexistente()
    {
        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1", role: "Administrador"));

        var result = await _service.ValidateClientForAssignmentAsync("c1");

        Assert.Equal(AdminCreditCardService.ClientNotFoundMessage, result.Error);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-100.0)]
    [InlineData(null)]
    public async Task Asignar_LimiteNoPositivo_DevuelveMensajeDelDocumento(double? limit)
    {
        var result = await _service.AssignAsync("c1", (decimal?)limit, TestData.AdminId);

        Assert.Equal("El límite de crédito debe ser mayor que cero.", result.Error);
        _cards.Verify(r => r.CreateAsync(It.IsAny<NewCreditCardDto>()), Times.Never);
    }

    [Fact]
    public async Task Asignar_Correcto_CreaLaTarjetaYNotificaSinDatosSensibles()
    {
        var result = await _service.AssignAsync("c1", 25_000m, TestData.AdminId);

        Assert.True(result.Success);
        Assert.Null(result.Error);
        _cards.Verify(r => r.CreateAsync(It.Is<NewCreditCardDto>(c =>
            c.ClientId == "c1" && c.AdminId == TestData.AdminId && c.CreditLimit == 25_000m)), Times.Once);
        _email.Verify(e => e.SendAsync(It.Is<EmailRequestDto>(m =>
            m.Subject == "Nueva tarjeta de crédito asignada" && m.Body.Contains("4321") && m.Body.Contains("25,000.00")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Asignar_FallaElCorreo_LaTarjetaNoSeRevierte()
    {
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP caído"));

        var result = await _service.AssignAsync("c1", 25_000m, TestData.AdminId);

        Assert.True(result.Success);
        Assert.Equal(AdminCreditCardService.CardEmailFailedMessage, result.Error);
    }

    [Fact]
    public async Task DeudaPromedio_SinClientesActivos_EsCero()
    {
        _users.Setup(u => u.GetActiveClientIdsAsync()).ReturnsAsync([]);

        Assert.Equal(0m, await _service.GetAverageDebtAsync());
    }

    [Fact]
    public async Task DeudaPromedio_EsLaDeudaTotalEntreLosClientesActivos()
    {
        _users.Setup(u => u.GetActiveClientIdsAsync()).ReturnsAsync(["c1", "c2", "c3", "c4"]);
        _dashboard.Setup(d => d.GetTotalDebtAsync(It.IsAny<IReadOnlyCollection<string>>())).ReturnsAsync(2_000m);

        Assert.Equal(500m, await _service.GetAverageDebtAsync());
    }

    // ---------------- Detalles ----------------

    [Fact]
    public async Task Detalle_TarjetaInexistente_DevuelveMensaje()
    {
        _cards.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((CreditCardListItemDto?)null);

        var result = await _service.GetDetailAsync(99);

        Assert.Equal("La tarjeta seleccionada no existe.", result.Error);
    }

    // ---------------- Editar límite ----------------

    [Fact]
    public async Task EditarLimite_TarjetaInexistente_DevuelveMensaje()
    {
        _cards.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((CreditCardListItemDto?)null);

        var result = await _service.UpdateLimitAsync(99, 5_000m);

        Assert.Equal("La tarjeta seleccionada no existe.", result.Error);
    }

    [Fact]
    public async Task EditarLimite_TarjetaCancelada_DevuelveMensaje()
    {
        _cards.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Card(CreditCardStatus.Cancelled));

        var result = await _service.UpdateLimitAsync(7, 5_000m);

        Assert.Equal("No se puede modificar una tarjeta cancelada.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task EditarLimite_NoPositivo_DevuelveMensaje(double limit)
    {
        _cards.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Card());

        var result = await _service.UpdateLimitAsync(7, (decimal)limit);

        Assert.Equal("El límite de la tarjeta debe ser mayor que cero.", result.Error);
    }

    [Fact]
    public async Task EditarLimite_Vacio_DevuelveRequerido()
    {
        _cards.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Card());

        var result = await _service.UpdateLimitAsync(7, null);

        Assert.Equal(AdminCreditCardService.LimitRequiredMessage, result.Error);
    }

    [Fact]
    public async Task EditarLimite_InferiorALaDeuda_DevuelveMensaje()
    {
        _cards.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Card(debt: 4_000m));

        var result = await _service.UpdateLimitAsync(7, 3_999.99m);

        Assert.Equal("El límite de la tarjeta no puede ser inferior al monto adeudado actualmente.", result.Error);
        _cards.Verify(r => r.UpdateLimitAsync(It.IsAny<int>(), It.IsAny<decimal>()), Times.Never);
    }

    [Fact]
    public async Task EditarLimite_IgualALaDeuda_EsValido()
    {
        _cards.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Card(debt: 4_000m));

        var result = await _service.UpdateLimitAsync(7, 4_000m);

        Assert.True(result.Success);
        _cards.Verify(r => r.UpdateLimitAsync(7, 4_000m), Times.Once);
        _email.Verify(e => e.SendAsync(It.Is<EmailRequestDto>(m =>
            m.Subject == "Modificación de límite de tarjeta" && m.Body.Contains("4321")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EditarLimite_FallaElCorreo_ElCambioQuedaAplicado()
    {
        _cards.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Card());
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        var result = await _service.UpdateLimitAsync(7, 20_000m);

        Assert.True(result.Success);
        Assert.Equal(AdminCreditCardService.LimitEmailFailedMessage, result.Error);
        _cards.Verify(r => r.UpdateLimitAsync(7, 20_000m), Times.Once);
    }

    // ---------------- Cancelar ----------------

    [Fact]
    public async Task Cancelar_ConDeudaPendiente_NoCancela()
    {
        _cards.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Card(debt: 0.01m));

        var result = await _service.CancelAsync(7);

        Assert.False(result.Success);
        Assert.Equal("Para cancelar esta tarjeta, el cliente debe saldar la totalidad de la deuda pendiente.", result.Error);
        _cards.Verify(r => r.CancelAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Cancelar_SinDeuda_CambiaElEstado()
    {
        _cards.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Card());

        var result = await _service.CancelAsync(7);

        Assert.True(result.Success);
        _cards.Verify(r => r.CancelAsync(7), Times.Once);
    }

    [Fact]
    public async Task Cancelar_YaCancelada_DevuelveMensaje()
    {
        _cards.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Card(CreditCardStatus.Cancelled));

        var result = await _service.CancelAsync(7);

        Assert.Equal(AdminCreditCardService.CardAlreadyCancelledMessage, result.Error);
    }

    [Fact]
    public async Task Cancelar_Inexistente_DevuelveMensaje()
    {
        _cards.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((CreditCardListItemDto?)null);

        var result = await _service.CancelAsync(99);

        Assert.Equal("La tarjeta seleccionada no existe.", result.Error);
    }
}
