using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.Loan;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.UnitTests.TestUtils;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArtemisBankingPro.UnitTests.Services;

public class AdminLoanServiceTests
{
    private readonly Mock<ILoanManagementRepository> _loans = new();
    private readonly Mock<ISavingsAccountManagementRepository> _accounts = new();
    private readonly Mock<IDashboardRepository> _dashboard = new();
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly AdminLoanService _service;

    public AdminLoanServiceTests()
    {
        _service = new AdminLoanService(_loans.Object, _accounts.Object, _dashboard.Object, _users.Object,
            _email.Object, NullLogger<AdminLoanService>.Instance);

        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1"));
        _users.Setup(u => u.GetFullNamesAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(new Dictionary<string, string>());
        _users.Setup(u => u.GetActiveClientIdsAsync()).ReturnsAsync(["c1", "c2"]);
        _accounts.Setup(a => a.HasActivePrincipalAsync("c1")).ReturnsAsync(true);
        SetDebts(currentDebt: 0m, totalSystemDebt: 2_000_000m); // promedio RD$1,000,000

        _loans.Setup(r => r.GetPagedAsync(It.IsAny<string?>(), It.IsAny<LoanStatus?>(), It.IsAny<bool>(),
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new PagedResultDto<LoanListItemDto> { Page = 1, PageSize = 20, Data = [] });
    }

    private void SetDebts(decimal currentDebt, decimal totalSystemDebt)
    {
        _accounts.Setup(a => a.GetDebtByClientAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(new Dictionary<string, decimal> { ["c1"] = currentDebt });
        _dashboard.Setup(d => d.GetTotalDebtAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(totalSystemDebt);
    }

    private static AssignLoanDto Form(int term = 12, decimal amount = 12_000m, decimal rate = 0m) =>
        new() { ClientId = "c1", TermInMonths = term, Amount = amount, AnnualInterestRate = rate };

    private static LoanListItemDto ActiveLoan(LoanStatus status = LoanStatus.Active) => new()
    {
        Id = 5, Number = "123456789", UserId = "c1", Amount = 12_000m, TermInMonths = 12,
        AnnualInterestRate = 12m, Status = status
    };

    // ---------------- Búsqueda ----------------

    [Fact]
    public async Task Search_SinCedulaNiEstado_MuestraSoloActivos()
    {
        await _service.SearchAsync(new LoanSearchDto(), 1);

        _loans.Verify(r => r.GetPagedAsync(null, LoanStatus.Active, false, 1, 20, It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task Search_ConCedulaSinEstado_MuestraTodosConActivosPrimero()
    {
        _users.Setup(u => u.GetClientByIdentificationAsync("001")).ReturnsAsync(TestData.User("c1"));
        _loans.Setup(r => r.UserHasLoansAsync("c1")).ReturnsAsync(true);

        await _service.SearchAsync(new LoanSearchDto { Identification = "001" }, 1);

        _loans.Verify(r => r.GetPagedAsync("c1", null, true, 1, 20, It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task Search_CedulaInexistente_DevuelveMensajeDelDocumento()
    {
        _users.Setup(u => u.GetClientByIdentificationAsync("999")).ReturnsAsync((UserDto?)null);

        var result = await _service.SearchAsync(new LoanSearchDto { Identification = "999" }, 1);

        Assert.False(result.Success);
        Assert.Equal("No existe un cliente registrado con esta cédula.", result.Error);
    }

    [Fact]
    public async Task Search_ClienteSinPrestamos_DevuelveMensajeDelDocumento()
    {
        _users.Setup(u => u.GetClientByIdentificationAsync("001")).ReturnsAsync(TestData.User("c1"));
        _loans.Setup(r => r.UserHasLoansAsync("c1")).ReturnsAsync(false);

        var result = await _service.SearchAsync(new LoanSearchDto { Identification = "001" }, 1);

        Assert.Equal("Este cliente no tiene préstamos registrados.", result.Error);
    }

    [Theory]
    [InlineData("Completados", LoanStatus.Completed)]
    [InlineData("Activos", LoanStatus.Active)]
    public async Task Search_FiltraPorEstado(string filter, LoanStatus expected)
    {
        await _service.SearchAsync(new LoanSearchDto { Status = filter }, 1);

        _loans.Verify(r => r.GetPagedAsync(null, expected, false, 1, 20, It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task Search_Todos_NoFiltraPorEstado()
    {
        await _service.SearchAsync(new LoanSearchDto { Status = "Todos" }, 1);

        _loans.Verify(r => r.GetPagedAsync(null, null, false, 1, 20, It.IsAny<DateTime>()), Times.Once);
    }

    // ---------------- Selección de cliente ----------------

    [Fact]
    public async Task ValidarCliente_SinSeleccion_PideSeleccionar()
    {
        var result = await _service.ValidateClientForAssignmentAsync(null);

        Assert.Equal("Debe seleccionar un cliente para continuar.", result.Error);
    }

    [Fact]
    public async Task ValidarCliente_ConPrestamoActivo_NoPermiteContinuar()
    {
        _loans.Setup(r => r.HasActiveLoanAsync("c1")).ReturnsAsync(true);

        var result = await _service.ValidateClientForAssignmentAsync("c1");

        Assert.Equal("Este cliente ya tiene un préstamo activo asignado.", result.Error);
    }

    [Fact]
    public async Task ValidarCliente_Inactivo_NoPermiteContinuar()
    {
        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1", isActive: false));

        var result = await _service.ValidateClientForAssignmentAsync("c1");

        Assert.False(result.Success);
        Assert.Equal(AdminLoanService.ClientInactiveMessage, result.Error);
    }

    [Fact]
    public async Task ValidarCliente_NoEsCliente_SeTrataComoInexistente()
    {
        _users.Setup(u => u.GetByIdAsync("c1")).ReturnsAsync(TestData.User("c1", role: "Cajero"));

        var result = await _service.ValidateClientForAssignmentAsync("c1");

        Assert.Equal(AdminLoanService.ClientNotFoundMessage, result.Error);
    }

    [Fact]
    public async Task ClientesElegibles_ExcluyeLosQueTienenPrestamoActivo()
    {
        _users.Setup(u => u.GetActiveClientsAsync(null))
            .ReturnsAsync([TestData.User("c1"), TestData.User("c2")]);
        _loans.Setup(r => r.GetClientIdsWithActiveLoanAsync(It.IsAny<IReadOnlyCollection<string>>()))
            .ReturnsAsync(new HashSet<string> { "c2" });

        var clients = await _service.GetEligibleClientsAsync(null);

        Assert.Single(clients);
        Assert.Equal("c1", clients[0].Id);
    }

    [Fact]
    public async Task DeudaPromedio_SinClientesActivos_EsCero()
    {
        _users.Setup(u => u.GetActiveClientIdsAsync()).ReturnsAsync([]);

        Assert.Equal(0m, await _service.GetAverageDebtAsync());
        _dashboard.Verify(d => d.GetTotalDebtAsync(It.IsAny<IReadOnlyCollection<string>>()), Times.Never);
    }

    [Fact]
    public async Task DeudaPromedio_EsLaDeudaTotalEntreLosClientesActivos()
    {
        Assert.Equal(1_000_000m, await _service.GetAverageDebtAsync());
    }

    // ---------------- Validaciones del formulario ----------------

    [Fact]
    public async Task Evaluar_PlazoInvalido_DevuelveMensajeDelDocumento()
    {
        var result = await _service.EvaluateAssignmentAsync(Form(term: 7));

        Assert.Equal("El plazo seleccionado no es válido.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Evaluar_MontoNoPositivo_DevuelveMensajeDelDocumento(decimal amount)
    {
        var result = await _service.EvaluateAssignmentAsync(Form(amount: amount));

        Assert.Equal("El monto a prestar debe ser mayor que cero.", result.Error);
    }

    [Fact]
    public async Task Evaluar_TasaNegativa_DevuelveMensajeDelDocumento()
    {
        var result = await _service.EvaluateAssignmentAsync(Form(rate: -1m));

        Assert.Equal("La tasa de interés anual no puede ser negativa.", result.Error);
    }

    [Fact]
    public async Task Evaluar_ClienteSinCuentaPrincipal_NoPermiteAsignar()
    {
        _accounts.Setup(a => a.HasActivePrincipalAsync("c1")).ReturnsAsync(false);

        var result = await _service.EvaluateAssignmentAsync(Form());

        Assert.Equal(AdminLoanService.NoPrincipalAccountMessage, result.Error);
    }

    // ---------------- Evaluación de riesgo ----------------

    [Fact]
    public async Task Riesgo_DeudaActualSuperaElPromedio_AlertaAltoRiesgo()
    {
        SetDebts(currentDebt: 1_500_000m, totalSystemDebt: 2_000_000m);

        var result = await _service.EvaluateAssignmentAsync(Form());

        Assert.Equal(LoanRiskLevel.AlreadyHighRisk, result.Data!.Level);
        Assert.Equal(AdminLoanService.AlreadyHighRiskMessage, result.Data.Message);
    }

    [Fact]
    public async Task Riesgo_ElNuevoPrestamoLoLlevaPorEncimaDelPromedio_AlertaFutura()
    {
        SetDebts(currentDebt: 900_000m, totalSystemDebt: 2_000_000m);

        var result = await _service.EvaluateAssignmentAsync(Form(amount: 200_000m));

        Assert.Equal(LoanRiskLevel.WillBecomeHighRisk, result.Data!.Level);
        Assert.Equal(AdminLoanService.WillBecomeHighRiskMessage, result.Data.Message);
        Assert.Equal(1_100_000m, result.Data.ProjectedDebt);
    }

    [Fact]
    public async Task Riesgo_ProyectadaIgualAlPromedio_NoMuestraAdvertencia()
    {
        SetDebts(currentDebt: 900_000m, totalSystemDebt: 2_000_000m);

        var result = await _service.EvaluateAssignmentAsync(Form(amount: 100_000m)); // tasa 0%: total a pagar = 100,000

        Assert.Equal(LoanRiskLevel.None, result.Data!.Level);
    }

    [Fact]
    public async Task Riesgo_SinClientesActivos_PromedioCero()
    {
        _users.Setup(u => u.GetActiveClientIdsAsync()).ReturnsAsync([]);

        var result = await _service.EvaluateAssignmentAsync(Form());

        Assert.Equal(0m, result.Data!.AverageDebt);
        Assert.Equal(LoanRiskLevel.WillBecomeHighRisk, result.Data.Level);
    }

    // ---------------- Asignación ----------------

    [Fact]
    public async Task Asignar_Correcto_CreaElPrestamoYEnviaCorreo()
    {
        _loans.Setup(r => r.CreateWithDisbursementAsync(It.IsAny<NewLoanDto>()))
            .ReturnsAsync(new LoanCreatedDto { Number = "123456789" });

        var result = await _service.AssignAsync(Form(rate: 12m), TestData.AdminId);

        Assert.True(result.Success);
        Assert.Null(result.Error);
        _loans.Verify(r => r.CreateWithDisbursementAsync(It.Is<NewLoanDto>(l =>
            l.ClientId == "c1" && l.AdminId == TestData.AdminId && l.Amount == 12_000m &&
            l.TermInMonths == 12 && l.Schedule.Count == 12)), Times.Once);
        _email.Verify(e => e.SendAsync(It.Is<EmailRequestDto>(m =>
            m.Subject == "Préstamo aprobado" && m.Body.Contains("123456789")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Asignar_FallaElCorreo_ElPrestamoNoSeRevierte()
    {
        _loans.Setup(r => r.CreateWithDisbursementAsync(It.IsAny<NewLoanDto>()))
            .ReturnsAsync(new LoanCreatedDto { Number = "123456789" });
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP caído"));

        var result = await _service.AssignAsync(Form(), TestData.AdminId);

        Assert.True(result.Success);
        Assert.Equal(AdminLoanService.LoanEmailFailedMessage, result.Error);
    }

    [Fact]
    public async Task Asignar_SinCuentaPrincipalAlDesembolsar_NoSeCompleta()
    {
        _loans.Setup(r => r.CreateWithDisbursementAsync(It.IsAny<NewLoanDto>())).ReturnsAsync((LoanCreatedDto?)null);

        var result = await _service.AssignAsync(Form(), TestData.AdminId);

        Assert.False(result.Success);
        Assert.Equal(AdminLoanService.NoPrincipalAccountMessage, result.Error);
        _email.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Asignar_DatosInvalidos_NoCreaNada()
    {
        var result = await _service.AssignAsync(Form(term: 13), TestData.AdminId);

        Assert.False(result.Success);
        _loans.Verify(r => r.CreateWithDisbursementAsync(It.IsAny<NewLoanDto>()), Times.Never);
    }

    // ---------------- Detalles ----------------

    [Fact]
    public async Task Detalle_PrestamoInexistente_DevuelveMensaje()
    {
        _loans.Setup(r => r.GetByIdAsync(99, It.IsAny<DateTime>())).ReturnsAsync((LoanListItemDto?)null);

        var result = await _service.GetDetailAsync(99);

        Assert.Equal("El préstamo seleccionado no existe.", result.Error);
    }

    // ---------------- Editar tasa ----------------

    [Fact]
    public async Task EditarTasa_PrestamoInexistente_DevuelveMensaje()
    {
        _loans.Setup(r => r.GetByIdAsync(99, It.IsAny<DateTime>())).ReturnsAsync((LoanListItemDto?)null);

        var result = await _service.UpdateRateAsync(99, 10m);

        Assert.Equal("El préstamo seleccionado no existe.", result.Error);
    }

    [Fact]
    public async Task EditarTasa_PrestamoCompletado_DevuelveMensaje()
    {
        _loans.Setup(r => r.GetByIdAsync(5, It.IsAny<DateTime>())).ReturnsAsync(ActiveLoan(LoanStatus.Completed));

        var result = await _service.UpdateRateAsync(5, 10m);

        Assert.Equal("Solo se puede modificar la tasa de interés de préstamos activos.", result.Error);
    }

    [Fact]
    public async Task EditarTasa_Negativa_DevuelveMensaje()
    {
        _loans.Setup(r => r.GetByIdAsync(5, It.IsAny<DateTime>())).ReturnsAsync(ActiveLoan());

        var result = await _service.UpdateRateAsync(5, -2m);

        Assert.Equal("La tasa de interés anual no puede ser negativa.", result.Error);
    }

    [Fact]
    public async Task EditarTasa_SinCuotasFuturasPendientes_DevuelveMensaje()
    {
        _loans.Setup(r => r.GetByIdAsync(5, It.IsAny<DateTime>())).ReturnsAsync(ActiveLoan());
        _loans.Setup(r => r.GetFuturePendingInstallmentsAsync(5, It.IsAny<DateTime>())).ReturnsAsync([]);

        var result = await _service.UpdateRateAsync(5, 10m);

        Assert.Equal("No existen cuotas futuras pendientes para recalcular.", result.Error);
        _loans.Verify(r => r.ApplyRateChangeAsync(It.IsAny<int>(), It.IsAny<decimal>(),
            It.IsAny<IReadOnlyList<InstallmentRecalcDto>>()), Times.Never);
    }

    [Fact]
    public async Task EditarTasa_RecalculaSoloLasCuotasFuturasPendientes()
    {
        _loans.Setup(r => r.GetByIdAsync(5, It.IsAny<DateTime>())).ReturnsAsync(ActiveLoan());
        var future = Enumerable.Range(1, 4).Select(i => new LoanInstallmentDto
        {
            Id = 100 + i, Number = 8 + i, DueDate = DateTime.Now.AddMonths(i),
            Amount = 1100m, InterestAmount = 100m, PrincipalAmount = 1000m, PendingBalance = 1100m
        }).ToList();
        _loans.Setup(r => r.GetFuturePendingInstallmentsAsync(5, It.IsAny<DateTime>())).ReturnsAsync(future);

        var result = await _service.UpdateRateAsync(5, 0m);

        Assert.True(result.Success);
        // Capital restante = 4 × 1,000 = 4,000; con 0% quedan 4 cuotas de 1,000 sobre las mismas fechas.
        _loans.Verify(r => r.ApplyRateChangeAsync(5, 0m, It.Is<IReadOnlyList<InstallmentRecalcDto>>(u =>
            u.Count == 4 && u.All(x => x.Amount == 1000m && x.InterestAmount == 0m) &&
            u.Select(x => x.Id).SequenceEqual(new[] { 101, 102, 103, 104 }))), Times.Once);
        _email.Verify(e => e.SendAsync(It.Is<EmailRequestDto>(m =>
            m.Subject == "Actualización de tasa de interés de préstamo"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EditarTasa_FallaElCorreo_LaTasaQuedaAplicada()
    {
        _loans.Setup(r => r.GetByIdAsync(5, It.IsAny<DateTime>())).ReturnsAsync(ActiveLoan());
        _loans.Setup(r => r.GetFuturePendingInstallmentsAsync(5, It.IsAny<DateTime>())).ReturnsAsync(
        [
            new LoanInstallmentDto { Id = 1, Number = 1, DueDate = DateTime.Now.AddMonths(1), Amount = 1000m, PrincipalAmount = 1000m }
        ]);
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        var result = await _service.UpdateRateAsync(5, 8m);

        Assert.True(result.Success);
        Assert.Equal(AdminLoanService.RateEmailFailedMessage, result.Error);
        _loans.Verify(r => r.ApplyRateChangeAsync(5, 8m, It.IsAny<IReadOnlyList<InstallmentRecalcDto>>()), Times.Once);
    }
}
