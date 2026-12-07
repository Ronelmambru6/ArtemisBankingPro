using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.Core.Application.ViewModels.OwnTransfer;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cliente.Controllers;

[Area("Cliente")]
[Authorize(Roles = "Cliente")]
public class TransfersController(IOwnTransferService transferService, IMapper mapper) : Controller
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var viewModel = await FillAccountsAsync(new OwnTransferViewModel());
        if (viewModel.Accounts.Count < 2)
            ModelState.AddModelError(string.Empty, OwnTransferService.NotEnoughAccountsMessage);

        return View(viewModel);
    }

    // Valida el formulario (incluidos los fondos) y muestra la pantalla de confirmación.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(OwnTransferViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(await FillAccountsAsync(viewModel));

        var preview = await transferService.PrepareAsync(
            CurrentUserId, viewModel.OriginAccountId, viewModel.DestinationAccountId, viewModel.Amount);
        if (!preview.Success)
        {
            ModelState.AddModelError(string.Empty, preview.Error!);
            return View(await FillAccountsAsync(viewModel));
        }

        return View("Confirm", mapper.Map<OwnTransferConfirmationViewModel>(preview.Data));
    }

    // Confirmar: ejecuta la transferencia. Cancelar es un enlace al Home del cliente.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(OwnTransferConfirmationViewModel viewModel)
    {
        var result = await transferService.ExecuteAsync(
            CurrentUserId, viewModel.OriginAccountId, viewModel.DestinationAccountId, viewModel.Amount);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = result.Message;
        if (result.Error is not null)
            TempData["WarningMessage"] = result.Error;

        return RedirectToAction("Index", "Home", new { area = "Cliente" });
    }

    private async Task<OwnTransferViewModel> FillAccountsAsync(OwnTransferViewModel viewModel)
    {
        var accounts = await transferService.GetAccountsAsync(CurrentUserId);
        viewModel.Accounts = mapper.Map<List<OwnTransferAccountOptionViewModel>>(accounts);
        return viewModel;
    }
}
