using ArtemisBankingPro.Core.Application.Dtos.Dashboard;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using Moq;
using Xunit;

namespace ArtemisBankingPro.UnitTests.Services;

public class AdminDashboardServiceTests
{
    private readonly Mock<IDashboardRepository> _repository = new();
    private readonly Mock<IUserService> _users = new();
    private readonly AdminDashboardService _service;

    public AdminDashboardServiceTests()
    {
        _service = new AdminDashboardService(_repository.Object, _users.Object);

        _repository.Setup(r => r.GetFinancialIndicatorsAsync(It.IsAny<DateTime>()))
            .ReturnsAsync(new FinancialIndicatorsDto
            {
                TotalTransactions = 10,
                TodayTransactions = 2,
                TotalPayments = 4,
                TodayPayments = 1,
                ActiveLoans = 3,
                ActiveCreditCards = 2,
                ActiveSavingsAccounts = 6,
                ActiveClientSavingsAccounts = 5
            });
        _users.Setup(u => u.CountClientsByStatusAsync())
            .ReturnsAsync(new ClientStatusCountDto { Active = 2, Inactive = 1 });
    }

    [Fact]
    public async Task GetIndicators_SinClientesActivos_PromedioDeDeudaEsCero()
    {
        _users.Setup(u => u.GetActiveClientIdsAsync()).ReturnsAsync(new List<string>());

        var result = await _service.GetIndicatorsAsync();

        Assert.Equal(0m, result.AverageDebtPerClient);
        _repository.Verify(r => r.GetTotalDebtAsync(It.IsAny<IReadOnlyCollection<string>>()), Times.Never);
    }

    [Fact]
    public async Task GetIndicators_PromedioEsDeudaTotalEntreClientesActivos()
    {
        _users.Setup(u => u.GetActiveClientIdsAsync()).ReturnsAsync(new List<string> { "c1", "c2", "c3" });
        _repository.Setup(r => r.GetTotalDebtAsync(It.IsAny<IReadOnlyCollection<string>>())).ReturnsAsync(1000m);

        var result = await _service.GetIndicatorsAsync();

        Assert.Equal(333.33m, result.AverageDebtPerClient);
    }

    [Fact]
    public async Task GetIndicators_ProductosFinancierosExcluyenCuentasDeComercios()
    {
        _users.Setup(u => u.GetActiveClientIdsAsync()).ReturnsAsync(new List<string>());

        var result = await _service.GetIndicatorsAsync();

        // 5 cuentas de clientes + 3 préstamos + 2 tarjetas (no las 6 cuentas totales)
        Assert.Equal(10, result.TotalFinancialProducts);
        Assert.Equal(6, result.ActiveSavingsAccounts);
        Assert.Equal(2, result.ActiveClients);
        Assert.Equal(1, result.InactiveClients);
    }
}
