using ArtemisBankingPro.Core.Application.Dtos.Dashboard;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface IDashboardRepository
{
    Task<FinancialIndicatorsDto> GetFinancialIndicatorsAsync(DateTime today);

    /// <summary>Monto pendiente de préstamos activos + deuda de tarjetas activas de esos clientes.</summary>
    Task<decimal> GetTotalDebtAsync(IReadOnlyCollection<string> clientIds);
}
