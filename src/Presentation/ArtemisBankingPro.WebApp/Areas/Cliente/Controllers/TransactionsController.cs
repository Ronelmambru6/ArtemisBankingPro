using System.Security.Claims;
using System.Text.Json;
using ArtemisBankingPro.Core.Application.Dtos.ClientTransactions;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.ClientTransactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cliente.Controllers;

[Area("Cliente")]
[Authorize(Roles = "Cliente")]
public class TransactionsController(IClientTransactionService transactionService) : Controller
{
    private const string PendingExpressKey = "PendingExpressTransfer";
    private const string PendingBeneficiaryKey = "PendingBeneficiaryTransfer";
    private const string PreviewKey = "PendingTransferPreview";

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // ======================= Express =======================

    [HttpGet]
    public async Task<IActionResult> Express()
    {
        var model = new ExpressTransferViewModel();
        await FillAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Express(ExpressTransferViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillAsync(model);
            return View(model);
        }

        var request = new ExpressTransferRequestDto
        {
            SourceAccountId = model.SourceAccountId!.Value,
            DestinationAccountNumber = model.DestinationAccountNumber,
            Amount = model.Amount!.Value
        };

        var result = await transactionService.PrepareExpressAsync(CurrentUserId, request);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillAsync(model);
            return View(model);
        }

        TempData[PendingExpressKey] = JsonSerializer.Serialize(request);
        TempData[PreviewKey] = JsonSerializer.Serialize(result.Data);
        return RedirectToAction(nameof(ExpressConfirm));
    }

    [HttpGet]
    public IActionResult ExpressConfirm() =>
        ConfirmationView(PendingExpressKey, "Confirmar transacción express", nameof(ExpressConfirm), nameof(Express));

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName(nameof(ExpressConfirm))]
    public async Task<IActionResult> ExpressConfirmPost()
    {
        TempData.Remove(PreviewKey);
        if (TempData[PendingExpressKey] is not string json)
            return RedirectToAction(nameof(Express));

        var request = JsonSerializer.Deserialize<ExpressTransferRequestDto>(json)!;
        return Finish(await transactionService.ExecuteExpressAsync(CurrentUserId, request));
    }

    // ======================= Beneficiarios =======================

    [HttpGet]
    public async Task<IActionResult> Beneficiary()
    {
        var model = new BeneficiaryTransferViewModel();
        await FillAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Beneficiary(BeneficiaryTransferViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillAsync(model);
            return View(model);
        }

        var request = new BeneficiaryTransferRequestDto
        {
            SourceAccountId = model.SourceAccountId!.Value,
            BeneficiaryId = model.BeneficiaryId!.Value,
            Amount = model.Amount!.Value
        };

        var result = await transactionService.PrepareBeneficiaryTransferAsync(CurrentUserId, request);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillAsync(model);
            return View(model);
        }

        TempData[PendingBeneficiaryKey] = JsonSerializer.Serialize(request);
        TempData[PreviewKey] = JsonSerializer.Serialize(result.Data);
        return RedirectToAction(nameof(BeneficiaryConfirm));
    }

    [HttpGet]
    public IActionResult BeneficiaryConfirm() =>
        ConfirmationView(PendingBeneficiaryKey, "Confirmar transacción a beneficiario", nameof(BeneficiaryConfirm), nameof(Beneficiary));

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName(nameof(BeneficiaryConfirm))]
    public async Task<IActionResult> BeneficiaryConfirmPost()
    {
        TempData.Remove(PreviewKey);
        if (TempData[PendingBeneficiaryKey] is not string json)
            return RedirectToAction(nameof(Beneficiary));

        var request = JsonSerializer.Deserialize<BeneficiaryTransferRequestDto>(json)!;
        return Finish(await transactionService.ExecuteBeneficiaryTransferAsync(CurrentUserId, request));
    }

    // ======================= Pagos =======================

    [HttpGet]
    public async Task<IActionResult> CreditCard()
    {
        var model = new ClientCardPaymentViewModel();
        await FillAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreditCard(ClientCardPaymentViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await transactionService.PayCreditCardAsync(CurrentUserId, new ClientCardPaymentRequestDto
            {
                CreditCardId = model.CreditCardId!.Value,
                SourceAccountId = model.SourceAccountId!.Value,
                Amount = model.Amount!.Value
            });

            if (result.Success)
                return Finish(result);

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await FillAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Loan()
    {
        var model = new ClientLoanPaymentViewModel();
        await FillAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Loan(ClientLoanPaymentViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await transactionService.PayLoanAsync(CurrentUserId, new ClientLoanPaymentRequestDto
            {
                LoanId = model.LoanId!.Value,
                SourceAccountId = model.SourceAccountId!.Value,
                Amount = model.Amount!.Value
            });

            if (result.Success)
                return Finish(result);

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await FillAsync(model);
        return View(model);
    }

    // ======================= Cancelar =======================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel()
    {
        TempData.Remove(PendingExpressKey);
        TempData.Remove(PendingBeneficiaryKey);
        TempData.Remove(PreviewKey);
        return RedirectToAction("Index", "Home", new { area = "Cliente" });
    }

    // ======================= Utilidades =======================

    private IActionResult ConfirmationView(string pendingKey, string title, string confirmAction, string formAction)
    {
        if (TempData.Peek(PreviewKey) is not string json || TempData.Peek(pendingKey) is null)
            return RedirectToAction(formAction);

        var preview = JsonSerializer.Deserialize<TransferPreviewDto>(json)!;
        return View("TransferConfirm", new TransferConfirmationViewModel
        {
            Title = title,
            DestinationHolder = preview.DestinationHolder,
            DestinationAccountNumber = preview.DestinationAccountNumber,
            Amount = preview.Amount,
            ConfirmAction = confirmAction
        });
    }

    /// <summary>Todas las operaciones terminan en el Home del cliente con su mensaje.</summary>
    private IActionResult Finish(OperationResultDto result)
    {
        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
            if (result.Error is not null) TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["ErrorMessage"] = result.Error;
        }

        return RedirectToAction("Index", "Home", new { area = "Cliente" });
    }

    private async Task<ClientTransactionOptionsDto> OptionsAsync() =>
        await transactionService.GetOptionsAsync(CurrentUserId);

    private static List<OptionViewModel> Map(IEnumerable<OptionDto> options) =>
        options.Select(o => new OptionViewModel { Id = o.Id, Label = o.Label }).ToList();

    private async Task FillAsync(ExpressTransferViewModel model) =>
        model.Accounts = Map((await OptionsAsync()).Accounts);

    private async Task FillAsync(BeneficiaryTransferViewModel model)
    {
        var options = await OptionsAsync();
        model.Accounts = Map(options.Accounts);
        model.Beneficiaries = Map(options.Beneficiaries);
    }

    private async Task FillAsync(ClientCardPaymentViewModel model)
    {
        var options = await OptionsAsync();
        model.Accounts = Map(options.Accounts);
        model.CreditCards = Map(options.CreditCards);
    }

    private async Task FillAsync(ClientLoanPaymentViewModel model)
    {
        var options = await OptionsAsync();
        model.Accounts = Map(options.Accounts);
        model.Loans = Map(options.Loans);
    }
}
