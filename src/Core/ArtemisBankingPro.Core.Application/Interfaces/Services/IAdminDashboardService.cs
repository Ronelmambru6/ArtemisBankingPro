using ArtemisBankingPro.Core.Application.Dtos.Dashboard;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IAdminDashboardService
{
    Task<AdminDashboardDto> GetIndicatorsAsync();
}
