using System.Security.Claims;
using System.Text.Json;
using ArtemisBankingPro.Core.Application.Dtos.Payments;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.ViewModels.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApp.Areas.Cajero.Controllers;

[Area("Cajero")]
[Authorize(Roles = "Cajero")]
public class CardPaymentsController(IPaymentService paymentService) : Controller
{
    private const string PendingKey = "PendingCardPayment";
    private const string PreviewKey = "PendingCardPaymentPreview";

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public IActionResult Index() => View(new CardPaymentViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CardPaymentViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var request = new CardPaymentRequestDto
        {
            SourceAccountNumber = viewModel.SourceAccountNumber,
            CardNumber = viewModel.CardNumber,
            Amount = viewModel.Amount!.Value
        };

        var result = await paymentService.PrepareCardPaymentAsync(request, CurrentUserId);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(viewModel);
        }

        // La solicitud viaja en TempData (cifrado) para no exponer el número completo de la tarjeta en la página.
        TempData[PendingKey] = JsonSerializer.Serialize(request);
        TempData[PreviewKey] = JsonSerializer.Serialize(result.Data);
        return RedirectToAction(nameof(Confirm));
    }

    [HttpGet]
    public IActionResult Confirm()
    {
        if (TempData.Peek(PreviewKey) is not string json || TempData.Peek(PendingKey) is null)
            return RedirectToAction(nameof(Index));

        var preview = JsonSerializer.Deserialize<PaymentPreviewDto>(json)!;
        return View("~/Areas/Cajero/Views/Shared/PaymentConfirm.cshtml", new PaymentConfirmationViewModel
        {
            Title = "Confirmar pago a tarjeta de crédito",
            SourceAccountHolder = preview.SourceAccountHolder,
            SourceAccountNumber = preview.SourceAccountNumber,
            TargetHolderCaption = "Titular de la tarjeta",
            TargetHolder = preview.TargetHolder,
            TargetCaption = "Tarjeta destino",
            TargetLabel = $"**** {preview.TargetLabel}",
            EnteredAmount = preview.EnteredAmount,
            EffectiveAmount = preview.EffectiveAmount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Confirm")]
    public async Task<IActionResult> ConfirmPost()
    {
        TempData.Remove(PreviewKey);
        if (TempData[PendingKey] is not string json)
            return RedirectToAction(nameof(Index));

        var request = JsonSerializer.Deserialize<CardPaymentRequestDto>(json)!;
        var result = await paymentService.ExecuteCardPaymentAsync(request, CurrentUserId);

        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
            if (result.Error is not null) TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["ErrorMessage"] = result.Error;
        }

        return RedirectToAction("Index", "Home", new { area = "Cajero" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel()
    {
        TempData.Remove(PendingKey);
        TempData.Remove(PreviewKey);
        return RedirectToAction("Index", "Home", new { area = "Cajero" });
    }
}
