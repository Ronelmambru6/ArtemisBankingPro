using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Cashier;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cajero.Controllers;

public class ThirdPartyTransfersController(IThirdPartyTransferService transferService, IMapper mapper) : CashierControllerBase
{
    [HttpGet]
    public IActionResult Index() => View(new ThirdPartyTransferViewModel());

    // Valida el formulario (incluidos los fondos) y muestra la pantalla de confirmación.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ThirdPartyTransferViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var preview = await transferService.PrepareAsync(
            viewModel.OriginAccountNumber, viewModel.DestinationAccountNumber, viewModel.Amount, CurrentUserId);
        if (!preview.Success)
        {
            ModelState.AddModelError(string.Empty, preview.Error!);
            return View(viewModel);
        }

        return View("Confirm", mapper.Map<ThirdPartyTransferConfirmationViewModel>(preview.Data));
    }

    // Confirmar: ejecuta la transacción. Cancelar es un enlace al Home del cajero.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(ThirdPartyTransferConfirmationViewModel viewModel)
    {
        var result = await transferService.ExecuteAsync(
            viewModel.OriginAccountNumber, viewModel.DestinationAccountNumber, viewModel.Amount, CurrentUserId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        SetSuccessMessages(result);
        return RedirectToAction("Index", "Home", new { area = "Cajero" });
    }
}
