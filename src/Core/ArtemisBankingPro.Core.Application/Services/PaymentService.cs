using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.Payments;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Services;

public class PaymentService(
    IPaymentRepository repository,
    IUserService userService,
    IEmailService emailService,
    ILogger<PaymentService> logger) : IPaymentService
{
    public const string InvalidAccountMessage = "El número de cuenta ingresado no corresponde a una cuenta válida.";
    public const string InvalidCardMessage = "El número de tarjeta ingresado no corresponde a una tarjeta válida.";
    public const string InvalidLoanMessage = "El número de préstamo ingresado no corresponde a un préstamo válido.";
    public const string InvalidAmountMessage = "El monto a pagar debe ser mayor que cero.";
    public const string NoCardDebtMessage = "La tarjeta seleccionada no tiene deuda pendiente.";
    public const string NoPendingInstallmentsMessage = "El préstamo seleccionado no tiene cuotas pendientes de pago.";
    public const string InsufficientFundsMessage = "El monto ingresado excede el saldo disponible de la cuenta.";
    public const string EmailFailedMessage = "El pago fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
    public const string PaymentSuccessMessage = "El pago fue realizado correctamente.";

    // ======================= Tarjeta de crédito =======================

    public async Task<OperationResultDto<PaymentPreviewDto>> PrepareCardPaymentAsync(CardPaymentRequestDto request, string responsibleUserId)
    {
        var validation = await ValidateCardPaymentAsync(request, responsibleUserId);
        if (!validation.Success)
            return OperationResultDto<PaymentPreviewDto>.Fail(validation.Error!);

        var (account, card, effective) = validation.Data;
        var names = await userService.GetFullNamesAsync([account.UserId, card.UserId]);

        return OperationResultDto<PaymentPreviewDto>.Ok(new PaymentPreviewDto
        {
            SourceAccountNumber = account.Number,
            SourceAccountHolder = names.GetValueOrDefault(account.UserId) ?? "—",
            TargetHolder = names.GetValueOrDefault(card.UserId) ?? "—",
            TargetLabel = card.LastFourDigits,
            EnteredAmount = request.Amount,
            EffectiveAmount = effective
        });
    }

    public async Task<OperationResultDto> ExecuteCardPaymentAsync(CardPaymentRequestDto request, string responsibleUserId)
    {
        // Se valida de nuevo: entre la confirmación y la ejecución pudo cambiar el balance o la deuda.
        var validation = await ValidateCardPaymentAsync(request, responsibleUserId);
        if (!validation.Success)
            return OperationResultDto.Fail(validation.Error!);

        var (account, card, effective) = validation.Data;

        var applied = await repository.ApplyCardPaymentAsync(account.Id, card.Id, effective, responsibleUserId);
        if (!applied)
        {
            await repository.RegisterRejectedAsync(account.Id, effective, card.LastFourDigits,
                TransactionOperation.CreditCardPayment, responsibleUserId, creditCardId: card.Id);
            return OperationResultDto.Fail(InsufficientFundsMessage);
        }

        logger.LogInformation("Pago de {Amount} a tarjeta ****{Last4} desde cuenta {Account} por {User}",
            effective, card.LastFourDigits, account.Number, responsibleUserId);

        var date = DateTime.Now;
        var emailsSent = await TrySendAsync(async () =>
        {
            var cardOwner = await userService.GetByIdAsync(card.UserId);
            if (cardOwner is not null)
                await emailService.SendAsync(new EmailRequestDto
                {
                    To = cardOwner.Email,
                    Subject = $"Pago realizado a la tarjeta {card.LastFourDigits}",
                    Body = Body(cardOwner.FullName,
                        $"Se ha realizado un pago a su tarjeta de crédito terminada en {card.LastFourDigits}.",
                        $"Monto pagado: RD${effective:N2}",
                        $"Cuenta origen terminada en: {LastFour(account.Number)}",
                        date)
                });

            if (account.UserId != card.UserId)
                await NotifySourceOwnerAsync(account, effective, $"la tarjeta terminada en {card.LastFourDigits}", date);
        });

        return emailsSent
            ? OperationResultDto.Ok(PaymentSuccessMessage)
            : new OperationResultDto { Success = true, Message = PaymentSuccessMessage, Error = EmailFailedMessage };
    }

    private async Task<OperationResultDto<(PaymentAccountDto Account, PaymentCardDto Card, decimal Effective)>> ValidateCardPaymentAsync(
        CardPaymentRequestDto request, string responsibleUserId)
    {
        var account = await repository.GetActiveAccountAsync(request.SourceAccountNumber.Trim());
        if (account is null)
            return Fail<(PaymentAccountDto, PaymentCardDto, decimal)>(InvalidAccountMessage);

        if (request.Amount <= 0)
            return Fail<(PaymentAccountDto, PaymentCardDto, decimal)>(InvalidAmountMessage);

        var cardNumber = request.CardNumber.Trim();
        var card = await repository.GetActiveCardAsync(cardNumber);
        if (card is null)
        {
            await repository.RegisterRejectedAsync(account.Id, request.Amount, LastFour(cardNumber),
                TransactionOperation.CreditCardPayment, responsibleUserId);
            return Fail<(PaymentAccountDto, PaymentCardDto, decimal)>(InvalidCardMessage);
        }

        if (card.Debt <= 0)
        {
            await repository.RegisterRejectedAsync(account.Id, request.Amount, card.LastFourDigits,
                TransactionOperation.CreditCardPayment, responsibleUserId, creditCardId: card.Id);
            return Fail<(PaymentAccountDto, PaymentCardDto, decimal)>(NoCardDebtMessage);
        }

        // Nunca se paga más que la deuda: el excedente no se descuenta.
        var effective = Math.Min(request.Amount, card.Debt);

        if (account.Balance < effective)
        {
            await repository.RegisterRejectedAsync(account.Id, effective, card.LastFourDigits,
                TransactionOperation.CreditCardPayment, responsibleUserId, creditCardId: card.Id);
            return Fail<(PaymentAccountDto, PaymentCardDto, decimal)>(InsufficientFundsMessage);
        }

        return OperationResultDto<(PaymentAccountDto, PaymentCardDto, decimal)>.Ok((account, card, effective));
    }

    // ======================= Préstamo =======================

    public async Task<OperationResultDto<PaymentPreviewDto>> PrepareLoanPaymentAsync(LoanPaymentRequestDto request, string responsibleUserId)
    {
        var validation = await ValidateLoanPaymentAsync(request, responsibleUserId);
        if (!validation.Success)
            return OperationResultDto<PaymentPreviewDto>.Fail(validation.Error!);

        var (account, loan, effective) = validation.Data;
        var names = await userService.GetFullNamesAsync([account.UserId, loan.UserId]);

        return OperationResultDto<PaymentPreviewDto>.Ok(new PaymentPreviewDto
        {
            SourceAccountNumber = account.Number,
            SourceAccountHolder = names.GetValueOrDefault(account.UserId) ?? "—",
            TargetHolder = names.GetValueOrDefault(loan.UserId) ?? "—",
            TargetLabel = loan.Number,
            EnteredAmount = request.Amount,
            EffectiveAmount = effective
        });
    }

    public async Task<OperationResultDto> ExecuteLoanPaymentAsync(LoanPaymentRequestDto request, string responsibleUserId)
    {
        var validation = await ValidateLoanPaymentAsync(request, responsibleUserId);
        if (!validation.Success)
            return OperationResultDto.Fail(validation.Error!);

        var (account, loan, effective) = validation.Data;

        var applied = await repository.ApplyLoanPaymentAsync(account.Id, loan.Id, effective, responsibleUserId);
        if (!applied)
        {
            await repository.RegisterRejectedAsync(account.Id, effective, loan.Number,
                TransactionOperation.LoanPayment, responsibleUserId, loanId: loan.Id);
            return OperationResultDto.Fail(InsufficientFundsMessage);
        }

        logger.LogInformation("Pago de {Amount} al préstamo {Loan} desde cuenta {Account} por {User}",
            effective, loan.Number, account.Number, responsibleUserId);

        var date = DateTime.Now;
        var emailsSent = await TrySendAsync(async () =>
        {
            var loanOwner = await userService.GetByIdAsync(loan.UserId);
            if (loanOwner is not null)
                await emailService.SendAsync(new EmailRequestDto
                {
                    To = loanOwner.Email,
                    Subject = $"Pago realizado al préstamo {loan.Number}",
                    Body = Body(loanOwner.FullName,
                        $"Se ha realizado un pago a su préstamo {loan.Number}.",
                        $"Monto pagado: RD${effective:N2}",
                        $"Cuenta origen terminada en: {LastFour(account.Number)}",
                        date)
                });

            if (account.UserId != loan.UserId)
                await NotifySourceOwnerAsync(account, effective, $"el préstamo {loan.Number}", date);
        });

        return emailsSent
            ? OperationResultDto.Ok(PaymentSuccessMessage)
            : new OperationResultDto { Success = true, Message = PaymentSuccessMessage, Error = EmailFailedMessage };
    }

    private async Task<OperationResultDto<(PaymentAccountDto Account, PaymentLoanDto Loan, decimal Effective)>> ValidateLoanPaymentAsync(
        LoanPaymentRequestDto request, string responsibleUserId)
    {
        var account = await repository.GetActiveAccountAsync(request.SourceAccountNumber.Trim());
        if (account is null)
            return Fail<(PaymentAccountDto, PaymentLoanDto, decimal)>(InvalidAccountMessage);

        if (request.Amount <= 0)
            return Fail<(PaymentAccountDto, PaymentLoanDto, decimal)>(InvalidAmountMessage);

        var loanNumber = request.LoanNumber.Trim();
        var loan = await repository.GetActiveLoanAsync(loanNumber);
        if (loan is null)
        {
            await repository.RegisterRejectedAsync(account.Id, request.Amount, loanNumber,
                TransactionOperation.LoanPayment, responsibleUserId);
            return Fail<(PaymentAccountDto, PaymentLoanDto, decimal)>(InvalidLoanMessage);
        }

        if (!loan.HasPendingInstallments || loan.PendingAmount <= 0)
        {
            await repository.RegisterRejectedAsync(account.Id, request.Amount, loan.Number,
                TransactionOperation.LoanPayment, responsibleUserId, loanId: loan.Id);
            return Fail<(PaymentAccountDto, PaymentLoanDto, decimal)>(NoPendingInstallmentsMessage);
        }

        // Nunca se descuenta más que el total pendiente del préstamo.
        var effective = Math.Min(request.Amount, loan.PendingAmount);

        if (account.Balance < effective)
        {
            await repository.RegisterRejectedAsync(account.Id, effective, loan.Number,
                TransactionOperation.LoanPayment, responsibleUserId, loanId: loan.Id);
            return Fail<(PaymentAccountDto, PaymentLoanDto, decimal)>(InsufficientFundsMessage);
        }

        return OperationResultDto<(PaymentAccountDto, PaymentLoanDto, decimal)>.Ok((account, loan, effective));
    }

    // ======================= Correo =======================

    private async Task NotifySourceOwnerAsync(PaymentAccountDto account, decimal amount, string target, DateTime date)
    {
        var owner = await userService.GetByIdAsync(account.UserId);
        if (owner is null)
            return;

        await emailService.SendAsync(new EmailRequestDto
        {
            To = owner.Email,
            Subject = $"Débito realizado desde su cuenta {LastFour(account.Number)}",
            Body = Body(owner.FullName,
                $"Se debitó dinero de su cuenta terminada en {LastFour(account.Number)} para realizar un pago a {target}.",
                $"Monto debitado: RD${amount:N2}",
                null,
                date)
        });
    }

    /// <summary>El pago nunca se revierte si el correo falla: se registra el error y se informa.</summary>
    private async Task<bool> TrySendAsync(Func<Task> send)
    {
        try
        {
            await send();
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de notificación del pago");
            return false;
        }
    }

    private static string Body(string name, string intro, string amountLine, string? accountLine, DateTime date)
    {
        var lines = new List<string?> { intro, amountLine, accountLine, $"Fecha y hora: {date:dd/MM/yyyy hh:mm:ss tt}" };
        var details = string.Join("<br>", lines.Where(l => l is not null).Select(l => WebUtility.HtmlEncode(l)));

        return $"""
            <p>Hola {WebUtility.HtmlEncode(name)},</p>
            <p>{details}</p>
            <p>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</p>
            """;
    }

    private static string LastFour(string value) => value.Length >= 4 ? value[^4..] : value;

    private static OperationResultDto<T> Fail<T>(string error) => OperationResultDto<T>.Fail(error);
}
