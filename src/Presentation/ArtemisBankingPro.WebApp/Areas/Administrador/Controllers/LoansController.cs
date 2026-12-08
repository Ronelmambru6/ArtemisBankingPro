using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Loan;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Loans;
using ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Administrador.Controllers;

[Area("Administrador")]
[Authorize(Roles = "Administrador")]
public class LoansController(IAdminLoanService loanService, IMapper mapper) : Controller
{
    // ---------------- Listado ----------------

    [HttpGet]
    public async Task<IActionResult> Index(string? identification, string? status, int page = 1)
    {
        var viewModel = new LoanIndexViewModel
        {
            Identification = identification,
            Status = status,
            Page = Math.Max(page, 1)
        };

        var result = await loanService.SearchAsync(
            new LoanSearchDto { Identification = identification, Status = status }, viewModel.Page);

        if (!result.Success)
        {
            viewModel.SearchMessage = result.Error;
            return View(viewModel);
        }

        viewModel.Loans = mapper.Map<List<LoanListItemViewModel>>(result.Data!.Data);
        viewModel.TotalPages = result.Data.TotalPages;
        viewModel.TotalRecords = result.Data.TotalRecords;
        return View(viewModel);
    }

    // ---------------- Asignar préstamo: paso 1 (seleccionar cliente) ----------------

    [HttpGet]
    public async Task<IActionResult> SelectClient(string? identification) =>
        View(await BuildSelectClientViewModel(identification, null));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectClient(string? selectedClientId, string? identification)
    {
        var validation = await loanService.ValidateClientForAssignmentAsync(selectedClientId);
        if (!validation.Success)
        {
            ModelState.AddModelError(string.Empty, validation.Error!);
            return View(await BuildSelectClientViewModel(identification, selectedClientId));
        }

        return RedirectToAction(nameof(Assign), new { clientId = selectedClientId });
    }

    // ---------------- Asignar préstamo: paso 2 (formulario) ----------------

    [HttpGet]
    public async Task<IActionResult> Assign(string? clientId)
    {
        var validation = await loanService.ValidateClientForAssignmentAsync(clientId);
        if (!validation.Success)
        {
            TempData["ErrorMessage"] = validation.Error;
            return RedirectToAction(nameof(SelectClient));
        }

        return View(new AssignLoanViewModel
        {
            ClientId = validation.Data!.Id,
            ClientName = validation.Data.FullName,
            ClientIdentification = validation.Data.Identification
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(AssignLoanViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var dto = mapper.Map<AssignLoanDto>(viewModel);

        // Valida el cliente y los datos, y evalúa el riesgo antes de registrar nada.
        var evaluation = await loanService.EvaluateAssignmentAsync(dto);
        if (!evaluation.Success)
        {
            ModelState.AddModelError(string.Empty, evaluation.Error!);
            return View(viewModel);
        }

        // Riesgo alto: pantalla de advertencia con Cancelar / Confirmar asignación.
        if (evaluation.Data!.Level != LoanRiskLevel.None)
        {
            var warning = mapper.Map<LoanRiskViewModel>(viewModel);
            mapper.Map(evaluation.Data, warning);
            return View("RiskWarning", warning);
        }

        return await CreateLoanAsync(dto, viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmAssign(LoanRiskViewModel viewModel)
    {
        var dto = mapper.Map<AssignLoanDto>(viewModel);
        var result = await loanService.AssignAsync(dto, CurrentUserId);

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        SetSuccessMessages(result);
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Ver detalles (tabla de amortización) ----------------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var result = await loanService.GetDetailAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(mapper.Map<LoanDetailViewModel>(result.Data));
    }

    // ---------------- Editar tasa de interés ----------------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await loanService.GetForRateEditAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(mapper.Map<EditLoanRateViewModel>(result.Data));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditLoanRateViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var result = await loanService.UpdateRateAsync(viewModel.Id, viewModel.AnnualInterestRate);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(viewModel);
        }

        SetSuccessMessages(result);
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Auxiliares ----------------

    private string CurrentUserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;

    private async Task<IActionResult> CreateLoanAsync(AssignLoanDto dto, AssignLoanViewModel viewModel)
    {
        var result = await loanService.AssignAsync(dto, CurrentUserId);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(viewModel);
        }

        SetSuccessMessages(result);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Éxito, y si el correo falló, un aviso informativo (la operación no se revierte).</summary>
    private void SetSuccessMessages(OperationResultDto result)
    {
        TempData["SuccessMessage"] = result.Message;
        if (result.Error is not null)
            TempData["WarningMessage"] = result.Error;
    }

    private async Task<SelectLoanClientViewModel> BuildSelectClientViewModel(string? identification, string? selectedClientId)
    {
        var clients = await loanService.GetEligibleClientsAsync(identification);
        return new SelectLoanClientViewModel
        {
            Identification = identification,
            SelectedClientId = selectedClientId,
            AverageDebt = await loanService.GetAverageDebtAsync(),
            Clients = mapper.Map<List<ClientOptionViewModel>>(clients)
        };
    }
}
