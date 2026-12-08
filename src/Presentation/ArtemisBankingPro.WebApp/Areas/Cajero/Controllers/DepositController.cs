using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Cashier;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cajero.Controllers;

public class DepositController(ICashierService cashierService, IMapper mapper) : CashierControllerBase
{
    [HttpGet]
    public IActionResult Index() => View(new DepositViewModel());

    // Valida el formulario y muestra la pantalla de confirmación.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(DepositViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var preview = await cashierService.PrepareDepositAsync(viewModel.AccountNumber, viewModel.Amount);
        if (!preview.Success)
        {
            ModelState.AddModelError(string.Empty, preview.Error!);
            return View(viewModel);
        }

        return View("Confirm", mapper.Map<CashierOperationConfirmationViewModel>(preview.Data));
    }

    // Confirmar: ejecuta el depósito. Cancelar es un enlace al Home del cajero.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(CashierOperationConfirmationViewModel viewModel)
    {
        var result = await cashierService.DepositAsync(viewModel.AccountNumber, viewModel.Amount, CurrentUserId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        SetSuccessMessages(result);
        return RedirectToAction("Index", "Home", new { area = "Cajero" });
    }
}
