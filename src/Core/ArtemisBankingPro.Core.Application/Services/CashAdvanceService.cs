using System.Globalization;
using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.CashAdvance;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Services;

public class CashAdvanceService(
    ICashAdvanceRepository repository,
    IUserService userService,
    IEmailService emailService,
    ILogger<CashAdvanceService> logger) : ICashAdvanceService
{
    /// <summary>Interés del avance de efectivo: 6.25 % del monto.</summary>
    public const decimal InterestRate = 0.0625m;

    public const string CardRequiredMessage = "La tarjeta de crédito origen es requerida.";
    public const string AccountRequiredMessage = "La cuenta de ahorro destino es requerida.";
    public const string AmountRequiredMessage = "El monto del avance es requerido.";
    public const string InvalidCardMessage = "La tarjeta seleccionada no es válida.";
    public const string InvalidAccountMessage = "La cuenta de ahorro seleccionada no es válida.";
    public const string CardInactiveMessage = "La tarjeta seleccionada no se encuentra activa.";
    public const string CardExpiredMessage = "La tarjeta seleccionada se encuentra vencida.";
    public const string AccountInactiveMessage = "La cuenta de ahorro seleccionada no se encuentra activa.";
    public const string InvalidAmountMessage = "El monto del avance debe ser mayor que cero.";
    public const string InsufficientCreditMessage = "El avance solicitado excede el crédito disponible de la tarjeta seleccionada.";
    public const string EmailFailedMessage =
        "El avance fue realizado correctamente, pero no fue posible enviar el correo de notificación.";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public async Task<CashAdvanceFormDto> GetFormOptionsAsync(string clientId) => new()
    {
        Cards = await repository.GetActiveCardsAsync(clientId),
        Accounts = await repository.GetActiveAccountsAsync(clientId)
    };

    /// <summary>Interés = monto x 6.25 % (redondeado a 2 decimales).</summary>
    public static decimal CalculateInterest(decimal amount) =>
        Math.Round(amount * InterestRate, 2, MidpointRounding.AwayFromZero);

    public async Task<OperationResultDto> RequestAsync(string clientId, int? cardId, int? accountId, decimal? amount)
    {
        if (cardId is null)
            return OperationResultDto.Fail(CardRequiredMessage);
        if (accountId is null)
            return OperationResultDto.Fail(AccountRequiredMessage);
        if (amount is null)
            return OperationResultDto.Fail(AmountRequiredMessage);

        var card = await repository.GetCardAsync(cardId.Value);
        if (card is null || card.UserId != clientId)
            return OperationResultDto.Fail(InvalidCardMessage);
        if (card.Status != CreditCardStatus.Active)
            return OperationResultDto.Fail(CardInactiveMessage);
        if (card.ExpirationDate < DateTime.Now)
            return OperationResultDto.Fail(CardExpiredMessage);

        var account = await repository.GetAccountAsync(accountId.Value);
        if (account is null || account.UserId != clientId)
            return OperationResultDto.Fail(InvalidAccountMessage);
        if (account.Status != SavingsAccountStatus.Active)
            return OperationResultDto.Fail(AccountInactiveMessage);

        if (amount <= 0)
            return OperationResultDto.Fail(InvalidAmountMessage);

        var interest = CalculateInterest(amount.Value);
        var total = amount.Value + interest;
        var now = DateTime.Now;

        // El repositorio revalida el crédito disponible dentro de la misma operación y, si no alcanza,
        // registra el consumo RECHAZADO sin afectar la cuenta ni la deuda.
        var outcome = await repository.ProcessAsync(card.Id, account.Id, amount.Value, total, clientId, now);
        if (outcome == CashAdvanceOutcome.NotAvailable)
            return OperationResultDto.Fail(InvalidCardMessage);

        if (outcome == CashAdvanceOutcome.InsufficientCredit)
        {
            logger.LogWarning(
                "Avance de {Amount} rechazado por crédito insuficiente en la tarjeta terminada en {LastFour}",
                amount.Value, card.LastFour);
            return OperationResultDto.Fail(InsufficientCreditMessage);
        }

        logger.LogInformation(
            "Avance de efectivo de {Amount} (interés {Interest}) desde la tarjeta terminada en {CardLastFour} a la cuenta terminada en {AccountLastFour}",
            amount.Value, interest, card.LastFour, LastFour(account.Number));

        var message = $"Avance de efectivo desde la tarjeta terminada en {card.LastFour} realizado correctamente.";

        try
        {
            var owner = await userService.GetByIdAsync(clientId);
            if (owner is not null)
                await emailService.SendAsync(BuildEmail(owner.Email, owner.FullName, card.LastFour, account.Number, amount.Value, interest, total, now));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo del avance desde la tarjeta terminada en {LastFour}", card.LastFour);
            return new OperationResultDto { Success = true, Message = message, Error = EmailFailedMessage };
        }

        return OperationResultDto.Ok(message);
    }

    private static string LastFour(string number) => number.Length >= 4 ? number[^4..] : number;

    private static EmailRequestDto BuildEmail(
        string to, string fullName, string cardLastFour, string accountNumber,
        decimal amount, decimal interest, decimal total, DateTime when)
    {
        var name = WebUtility.HtmlEncode(fullName);

        return new EmailRequestDto
        {
            To = to,
            Subject = $"Avance de efectivo desde la tarjeta {cardLastFour}",
            Body = $"""
                <p>Hola {name},</p>
                <p>Se ha realizado un avance de efectivo desde su tarjeta terminada en {cardLastFour}.</p>
                <p>
                    Monto depositado: RD${amount.ToString("N2", Culture)}<br />
                    Interés aplicado: RD${interest.ToString("N2", Culture)}<br />
                    Total cargado a la tarjeta: RD${total.ToString("N2", Culture)}<br />
                    Cuenta destino terminada en: {LastFour(accountNumber)}<br />
                    Fecha: {when.ToString("dd/MM/yyyy", Culture)}<br />
                    Hora: {when.ToString("hh:mm:ss tt", Culture)}
                </p>
                <p>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</p>
                """
        };
    }
}
