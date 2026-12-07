using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Administrador.Controllers;

[Area("Administrador")]
[Authorize(Roles = "Administrador")]
public class SavingsAccountsController(IAdminSavingsAccountService accountService, IMapper mapper) : Controller
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // ---------------- Listado ----------------

    [HttpGet]
    public async Task<IActionResult> Index(string? identification, string? status, string? type, int page = 1)
    {
        var viewModel = new SavingsAccountIndexViewModel
        {
            Identification = identification,
            Status = status,
            Type = type,
            Page = Math.Max(page, 1)
        };

        var search = new SavingsAccountSearchDto { Identification = identification, Status = status, Type = type };
        var result = await accountService.SearchAsync(search, viewModel.Page);

        if (!result.Success)
        {
            viewModel.SearchMessage = result.Error;
            return View(viewModel);
        }

        viewModel.Accounts = mapper.Map<List<SavingsAccountListItemViewModel>>(result.Data!.Data);
        viewModel.TotalPages = result.Data.TotalPages;
        viewModel.TotalRecords = result.Data.TotalRecords;
        return View(viewModel);
    }

    // ---------------- Asignar cuenta: paso 1 (seleccionar cliente) ----------------

    [HttpGet]
    public async Task<IActionResult> SelectClient(string? identification)
    {
        return View(await BuildSelectClientViewModel(identification, null));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectClient(string? selectedClientId, string? identification)
    {
        var validation = await accountService.ValidateClientForAssignmentAsync(selectedClientId);
        if (!validation.Success)
        {
            ModelState.AddModelError(string.Empty, validation.Error!);
            return View(await BuildSelectClientViewModel(identification, selectedClientId));
        }

        return RedirectToAction(nameof(Assign), new { clientId = selectedClientId });
    }

    // ---------------- Asignar cuenta: paso 2 (balance inicial) ----------------

    [HttpGet]
    public async Task<IActionResult> Assign(string? clientId)
    {
        var validation = await accountService.ValidateClientForAssignmentAsync(clientId);
        if (!validation.Success)
        {
            TempData["ErrorMessage"] = validation.Error;
            return RedirectToAction(nameof(SelectClient));
        }

        return View(new AssignSavingsAccountViewModel
        {
            ClientId = validation.Data!.Id,
            ClientName = validation.Data.FullName,
            ClientIdentification = validation.Data.Identification
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(AssignSavingsAccountViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var result = await accountService.AssignSecondaryAsync(viewModel.ClientId, viewModel.InitialBalance!.Value, CurrentUserId);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(viewModel);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Ver detalles ----------------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var result = await accountService.GetDetailAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(mapper.Map<SavingsAccountDetailViewModel>(result.Data));
    }

    // ---------------- Cancelar ----------------

    [HttpGet]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await accountService.GetForCancellationAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(mapper.Map<CancelSavingsAccountViewModel>(result.Data));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Cancel")]
    public async Task<IActionResult> CancelConfirmed(int id)
    {
        var result = await accountService.CancelAsync(id, CurrentUserId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success ? result.Message : result.Error;
        return RedirectToAction(nameof(Index));
    }

    private async Task<SelectClientViewModel> BuildSelectClientViewModel(string? identification, string? selectedClientId)
    {
        var clients = await accountService.GetActiveClientsAsync(identification);
        return new SelectClientViewModel
        {
            Identification = identification,
            SelectedClientId = selectedClientId,
            Clients = mapper.Map<List<ClientOptionViewModel>>(clients)
        };
    }
}
