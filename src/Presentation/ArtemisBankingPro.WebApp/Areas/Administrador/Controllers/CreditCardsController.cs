using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.CreditCards;
using ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Administrador.Controllers;

[Area("Administrador")]
[Authorize(Roles = "Administrador")]
public class CreditCardsController(IAdminCreditCardService cardService, IMapper mapper) : Controller
{
    private string CurrentUserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;

    // ---------------- Listado ----------------

    [HttpGet]
    public async Task<IActionResult> Index(string? identification, string? status, int page = 1)
    {
        var viewModel = new CreditCardIndexViewModel
        {
            Identification = identification,
            Status = status,
            Page = Math.Max(page, 1)
        };

        var result = await cardService.SearchAsync(
            new CreditCardSearchDto { Identification = identification, Status = status }, viewModel.Page);

        if (!result.Success)
        {
            viewModel.SearchMessage = result.Error;
            return View(viewModel);
        }

        viewModel.Cards = mapper.Map<List<CreditCardListItemViewModel>>(result.Data!.Data);
        viewModel.TotalPages = result.Data.TotalPages;
        viewModel.TotalRecords = result.Data.TotalRecords;
        return View(viewModel);
    }

    // ---------------- Asignar tarjeta: paso 1 (seleccionar cliente) ----------------

    [HttpGet]
    public async Task<IActionResult> SelectClient(string? identification) =>
        View(await BuildSelectClientViewModel(identification, null));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectClient(string? selectedClientId, string? identification)
    {
        var validation = await cardService.ValidateClientForAssignmentAsync(selectedClientId);
        if (!validation.Success)
        {
            ModelState.AddModelError(string.Empty, validation.Error!);
            return View(await BuildSelectClientViewModel(identification, selectedClientId));
        }

        return RedirectToAction(nameof(Assign), new { clientId = selectedClientId });
    }

    // ---------------- Asignar tarjeta: paso 2 (límite de crédito) ----------------

    [HttpGet]
    public async Task<IActionResult> Assign(string? clientId)
    {
        var validation = await cardService.ValidateClientForAssignmentAsync(clientId);
        if (!validation.Success)
        {
            TempData["ErrorMessage"] = validation.Error;
            return RedirectToAction(nameof(SelectClient));
        }

        return View(new AssignCreditCardViewModel
        {
            ClientId = validation.Data!.Id,
            ClientName = validation.Data.FullName,
            ClientIdentification = validation.Data.Identification
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(AssignCreditCardViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var result = await cardService.AssignAsync(viewModel.ClientId, viewModel.CreditLimit, CurrentUserId);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(viewModel);
        }

        SetSuccessMessages(result);
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Ver detalles (consumos) ----------------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var result = await cardService.GetDetailAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(mapper.Map<CreditCardDetailViewModel>(result.Data));
    }

    // ---------------- Editar límite ----------------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await cardService.GetForEditAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(mapper.Map<EditCreditCardViewModel>(result.Data));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditCreditCardViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var result = await cardService.UpdateLimitAsync(viewModel.Id, viewModel.CreditLimit);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(viewModel);
        }

        SetSuccessMessages(result);
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Cancelar ----------------

    [HttpGet]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await cardService.GetForCancellationAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(mapper.Map<CancelCreditCardViewModel>(result.Data));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Cancel")]
    public async Task<IActionResult> CancelConfirmed(int id)
    {
        var result = await cardService.CancelAsync(id);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success ? result.Message : result.Error;
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Auxiliares ----------------

    /// <summary>Éxito, y si el correo falló, un aviso informativo (la operación no se revierte).</summary>
    private void SetSuccessMessages(OperationResultDto result)
    {
        TempData["SuccessMessage"] = result.Message;
        if (result.Error is not null)
            TempData["WarningMessage"] = result.Error;
    }

    private async Task<SelectCardClientViewModel> BuildSelectClientViewModel(string? identification, string? selectedClientId)
    {
        var clients = await cardService.GetActiveClientsAsync(identification);
        return new SelectCardClientViewModel
        {
            Identification = identification,
            SelectedClientId = selectedClientId,
            AverageDebt = await cardService.GetAverageDebtAsync(),
            Clients = mapper.Map<List<ClientOptionViewModel>>(clients)
        };
    }
}
