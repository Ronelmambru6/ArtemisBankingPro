using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Cashier;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cajero.Controllers;

public class HomeController(ICashierService cashierService, IMapper mapper) : CashierControllerBase
{
    public async Task<IActionResult> Index()
    {
        var indicators = await cashierService.GetIndicatorsAsync(CurrentUserId);
        return View(mapper.Map<CashierHomeViewModel>(indicators));
    }
}
