using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.ClientProducts;
using ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cliente.Controllers;

[Area("Cliente")]
[Authorize(Roles = "Cliente")]
public class HomeController(IClientProductService productService, IMapper mapper) : Controller
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var products = await productService.GetActiveProductsAsync(CurrentUserId);
        return View(mapper.Map<ClientHomeViewModel>(products));
    }

    public async Task<IActionResult> Account(int id)
    {
        var result = await productService.GetAccountDetailAsync(CurrentUserId, id);
        if (!result.Success)
            return BackHome(result.Error);

        return View(mapper.Map<SavingsAccountDetailViewModel>(result.Data));
    }

    public async Task<IActionResult> Loan(int id)
    {
        var result = await productService.GetLoanDetailAsync(CurrentUserId, id);
        if (!result.Success)
            return BackHome(result.Error);

        return View(mapper.Map<ClientLoanDetailViewModel>(result.Data));
    }

    public async Task<IActionResult> CreditCard(int id)
    {
        var result = await productService.GetCreditCardDetailAsync(CurrentUserId, id);
        if (!result.Success)
            return BackHome(result.Error);

        return View(mapper.Map<ClientCreditCardDetailViewModel>(result.Data));
    }

    private IActionResult BackHome(string? error)
    {
        TempData["ErrorMessage"] = error;
        return RedirectToAction(nameof(Index));
    }
}
