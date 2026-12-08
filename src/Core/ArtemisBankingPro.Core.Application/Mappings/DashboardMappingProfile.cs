using ArtemisBankingPro.Core.Application.Dtos.Dashboard;
using ArtemisBankingPro.Core.Application.ViewModels.Dashboard;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Mappings;

public class DashboardMappingProfile : Profile
{
    public DashboardMappingProfile()
    {
        CreateMap<AdminDashboardDto, AdminDashboardViewModel>();
    }
}
