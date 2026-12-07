using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Cashier;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cajero.Controllers;

public class WithdrawalController(ICashierService cashierService, IMapper mapper) : CashierControllerBase
{
    [HttpGet]
    public IActionResult Index() => View(new WithdrawalViewModel());

    // Valida el formulario (incluidos los fondos) y muestra la pantalla de confirmación.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(WithdrawalViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var preview = await cashierService.PrepareWithdrawalAsync(viewModel.AccountNumber, viewModel.Amount, CurrentUserId);
        if (!preview.Success)
        {
            ModelState.AddModelError(string.Empty, preview.Error!);
            return View(viewModel);
        }

        return View("Confirm", mapper.Map<CashierOperationConfirmationViewModel>(preview.Data));
    }

    // Confirmar: ejecuta el retiro. Cancelar es un enlace al Home del cajero.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(CashierOperationConfirmationViewModel viewModel)
    {
        var result = await cashierService.WithdrawAsync(viewModel.AccountNumber, viewModel.Amount, CurrentUserId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        SetSuccessMessages(result);
        return RedirectToAction("Index", "Home", new { area = "Cajero" });
    }
}
