using ArtemisBankingPro.Core.Application.Dtos.Dashboard;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;

namespace ArtemisBankingPro.Core.Application.Services;

public class AdminDashboardService(IDashboardRepository dashboardRepository, IUserService userService)
    : IAdminDashboardService
{
    public async Task<AdminDashboardDto> GetIndicatorsAsync()
    {
        var indicators = await dashboardRepository.GetFinancialIndicatorsAsync(DateTime.Today);
        var clients = await userService.CountClientsByStatusAsync();

        // Promedio de deuda: deuda total de los clientes activos / cantidad de clientes activos.
        var activeClientIds = await userService.GetActiveClientIdsAsync();
        var totalDebt = activeClientIds.Count == 0
            ? 0m
            : await dashboardRepository.GetTotalDebtAsync(activeClientIds);
        var averageDebt = activeClientIds.Count == 0
            ? 0m
            : Math.Round(totalDebt / activeClientIds.Count, 2);

        return new AdminDashboardDto
        {
            TotalTransactions = indicators.TotalTransactions,
            TodayTransactions = indicators.TodayTransactions,
            TotalPayments = indicators.TotalPayments,
            TodayPayments = indicators.TodayPayments,
            ActiveClients = clients.Active,
            InactiveClients = clients.Inactive,
            TotalFinancialProducts = indicators.ActiveClientSavingsAccounts + indicators.ActiveLoans + indicators.ActiveCreditCards,
            ActiveLoans = indicators.ActiveLoans,
            ActiveCreditCards = indicators.ActiveCreditCards,
            ActiveSavingsAccounts = indicators.ActiveSavingsAccounts,
            AverageDebtPerClient = averageDebt
        };
    }
}
