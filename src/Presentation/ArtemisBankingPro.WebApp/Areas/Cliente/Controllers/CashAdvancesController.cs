using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.CashAdvance;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cliente.Controllers;

[Area("Cliente")]
[Authorize(Roles = "Cliente")]
public class CashAdvancesController(ICashAdvanceService cashAdvanceService, IMapper mapper) : Controller
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index() => View(await FillOptionsAsync(new CashAdvanceViewModel()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CashAdvanceViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(await FillOptionsAsync(viewModel));

        var result = await cashAdvanceService.RequestAsync(
            CurrentUserId, viewModel.CreditCardId, viewModel.SavingsAccountId, viewModel.Amount);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(await FillOptionsAsync(viewModel));
        }

        TempData["SuccessMessage"] = result.Message;
        if (result.Error is not null)
            TempData["WarningMessage"] = result.Error;

        return RedirectToAction("Index", "Home", new { area = "Cliente" });
    }

    private async Task<CashAdvanceViewModel> FillOptionsAsync(CashAdvanceViewModel viewModel)
    {
        var options = await cashAdvanceService.GetFormOptionsAsync(CurrentUserId);
        viewModel.Cards = mapper.Map<List<CashAdvanceOptionViewModel>>(options.Cards);
        viewModel.Accounts = mapper.Map<List<CashAdvanceOptionViewModel>>(options.Accounts);
        return viewModel;
    }
}
