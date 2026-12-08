using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Dashboard;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Administrador.Controllers;

[Area("Administrador")]
[Authorize(Roles = "Administrador")]
public class HomeController(IAdminDashboardService dashboardService, IMapper mapper) : Controller
{
    public async Task<IActionResult> Index()
    {
        var indicators = await dashboardService.GetIndicatorsAsync();
        return View(mapper.Map<AdminDashboardViewModel>(indicators));
    }
}
