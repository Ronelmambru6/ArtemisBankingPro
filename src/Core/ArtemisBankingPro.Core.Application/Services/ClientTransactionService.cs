using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.ClientTransactions;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.Payments;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Services;

public class ClientTransactionService(
    ITransferRepository transferRepository,
    IPaymentRepository paymentRepository,
    IClientProductRepository productRepository,
    IPaymentService paymentService,
    IUserService userService,
    IEmailService emailService,
    ILogger<ClientTransactionService> logger) : IClientTransactionService
{
    // Comunes
    public const string InvalidSourceMessage = "La cuenta de origen seleccionada no es válida.";
    public const string InvalidAmountTransferMessage = "El monto a transferir debe ser mayor que cero.";
    public const string TransferSuccessMessage = "La transacción fue realizada correctamente.";
    public const string TransferEmailFailedMessage =
        "La transacción fue realizada correctamente, pero no fue posible enviar una o más notificaciones por correo.";

    // Express
    public const string InvalidDestinationMessage = "El número de cuenta ingresado no corresponde a una cuenta válida.";
    public const string ExpressInsufficientFundsMessage = "El monto ingresado excede el saldo disponible de la cuenta seleccionada.";
    public const string SameAccountMessage = "La cuenta destino no puede ser la misma cuenta de origen.";

    // Beneficiarios
    public const string NoBeneficiariesMessage = "No tiene beneficiarios registrados.";
    public const string InvalidBeneficiaryMessage = "El beneficiario seleccionado no es válido.";
    public const string BeneficiaryUnavailableMessage = "La cuenta del beneficiario no se encuentra disponible.";
    public const string BeneficiaryInsufficientFundsMessage = "No dispone de fondos suficientes para realizar esta transacción.";

    // Pagos
    public const string InvalidCardMessage = "La tarjeta seleccionada no es válida.";
    public const string InvalidLoanMessage = "El préstamo seleccionado no es válido.";
    public const string PaymentInsufficientFundsMessage = "No dispone del monto requerido en la cuenta seleccionada.";

    // ======================= Opciones de los formularios =======================

    public async Task<ClientTransactionOptionsDto> GetOptionsAsync(string userId)
    {
        var accounts = await productRepository.GetActiveAccountsAsync(userId);
        var cards = await productRepository.GetActiveCreditCardsAsync(userId);
        var loans = await productRepository.GetActiveLoansAsync(userId, DateTime.Today);
        var beneficiaries = await transferRepository.GetBeneficiariesAsync(userId);
        var names = await userService.GetFullNamesAsync(beneficiaries.Select(b => b.AccountUserId).Distinct().ToList());

        return new ClientTransactionOptionsDto
        {
            Accounts = accounts
                .OrderBy(a => a.Type == AccountType.Principal ? 0 : 1).ThenByDescending(a => a.Balance)
                .Select(a => new OptionDto { Id = a.Id, Label = $"{a.Number} ({a.Type.ToLabel()}) — RD$ {a.Balance:N2}" })
                .ToList(),
            CreditCards = cards
                .Select(c => new OptionDto { Id = c.Id, Label = $"{EnumLabels.MaskCardNumber(c.Number)} — Deuda RD$ {c.Debt:N2}" })
                .ToList(),
            Loans = loans
                .Select(l => new OptionDto { Id = l.Id, Label = $"{l.Number} — Pendiente RD$ {l.PendingAmount:N2}" })
                .ToList(),
            Beneficiaries = beneficiaries
                .Select(b => new OptionDto
                {
                    Id = b.BeneficiaryId,
                    Label = $"{b.AccountNumber} — {names.GetValueOrDefault(b.AccountUserId) ?? "—"}"
                })
                .ToList()
        };
    }

    // ======================= Transacción Express =======================

    public async Task<OperationResultDto<TransferPreviewDto>> PrepareExpressAsync(string userId, ExpressTransferRequestDto request)
    {
        var validation = await ValidateExpressAsync(userId, request);
        return validation.Success
            ? OperationResultDto<TransferPreviewDto>.Ok(await BuildPreviewAsync(validation.Data.Destination, request.Amount))
            : OperationResultDto<TransferPreviewDto>.Fail(validation.Error!);
    }

    public async Task<OperationResultDto> ExecuteExpressAsync(string userId, ExpressTransferRequestDto request)
    {
        var validation = await ValidateExpressAsync(userId, request);
        if (!validation.Success)
            return OperationResultDto.Fail(validation.Error!);

        var (source, destination) = validation.Data;
        return await ExecuteTransferAsync(userId, source, destination, request.Amount,
            TransactionOperation.ExpressTransfer, ExpressInsufficientFundsMessage);
    }

    private async Task<OperationResultDto<(PaymentAccountDto Source, PaymentAccountDto Destination)>> ValidateExpressAsync(
        string userId, ExpressTransferRequestDto request)
    {
        var source = await transferRepository.GetOwnedActiveAccountAsync(request.SourceAccountId, userId);
        if (source is null)
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(InvalidSourceMessage);

        if (request.Amount <= 0)
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(InvalidAmountTransferMessage);

        var destination = await paymentRepository.GetActiveAccountAsync(request.DestinationAccountNumber.Trim());
        if (destination is null)
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(InvalidDestinationMessage);

        if (destination.Id == source.Id)
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(SameAccountMessage);

        if (source.Balance < request.Amount)
        {
            await paymentRepository.RegisterRejectedAsync(source.Id, request.Amount, destination.Number,
                TransactionOperation.ExpressTransfer, userId);
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(ExpressInsufficientFundsMessage);
        }

        return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Ok((source, destination));
    }

    // ======================= Transacción a beneficiarios =======================

    public async Task<OperationResultDto<TransferPreviewDto>> PrepareBeneficiaryTransferAsync(string userId, BeneficiaryTransferRequestDto request)
    {
        var validation = await ValidateBeneficiaryTransferAsync(userId, request);
        return validation.Success
            ? OperationResultDto<TransferPreviewDto>.Ok(await BuildPreviewAsync(validation.Data.Destination, request.Amount))
            : OperationResultDto<TransferPreviewDto>.Fail(validation.Error!);
    }

    public async Task<OperationResultDto> ExecuteBeneficiaryTransferAsync(string userId, BeneficiaryTransferRequestDto request)
    {
        var validation = await ValidateBeneficiaryTransferAsync(userId, request);
        if (!validation.Success)
            return OperationResultDto.Fail(validation.Error!);

        var (source, destination) = validation.Data;
        return await ExecuteTransferAsync(userId, source, destination, request.Amount,
            TransactionOperation.BeneficiaryTransfer, BeneficiaryInsufficientFundsMessage);
    }

    private async Task<OperationResultDto<(PaymentAccountDto Source, PaymentAccountDto Destination)>> ValidateBeneficiaryTransferAsync(
        string userId, BeneficiaryTransferRequestDto request)
    {
        var beneficiaries = await transferRepository.GetBeneficiariesAsync(userId);
        if (beneficiaries.Count == 0)
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(NoBeneficiariesMessage);

        var beneficiary = await transferRepository.GetBeneficiaryAsync(request.BeneficiaryId, userId);
        if (beneficiary is null)
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(InvalidBeneficiaryMessage);

        if (!beneficiary.AccountIsActive)
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(BeneficiaryUnavailableMessage);

        var source = await transferRepository.GetOwnedActiveAccountAsync(request.SourceAccountId, userId);
        if (source is null)
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(InvalidSourceMessage);

        if (request.Amount <= 0)
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(InvalidAmountTransferMessage);

        if (beneficiary.AccountId == source.Id)
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(SameAccountMessage);

        if (source.Balance < request.Amount)
        {
            await paymentRepository.RegisterRejectedAsync(source.Id, request.Amount, beneficiary.AccountNumber,
                TransactionOperation.BeneficiaryTransfer, userId);
            return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Fail(BeneficiaryInsufficientFundsMessage);
        }

        var destination = new PaymentAccountDto
        {
            Id = beneficiary.AccountId,
            Number = beneficiary.AccountNumber,
            UserId = beneficiary.AccountUserId
        };
        return OperationResultDto<(PaymentAccountDto, PaymentAccountDto)>.Ok((source, destination));
    }

    // ======================= Pagos (reutilizan PaymentService del #17) =======================

    public async Task<OperationResultDto> PayCreditCardAsync(string userId, ClientCardPaymentRequestDto request)
    {
        var cardNumber = await transferRepository.GetOwnedActiveCardNumberAsync(request.CreditCardId, userId);
        if (cardNumber is null)
            return OperationResultDto.Fail(InvalidCardMessage);

        var source = await transferRepository.GetOwnedActiveAccountAsync(request.SourceAccountId, userId);
        if (source is null)
            return OperationResultDto.Fail(InvalidSourceMessage);

        var result = await paymentService.ExecuteCardPaymentAsync(new CardPaymentRequestDto
        {
            SourceAccountNumber = source.Number,
            CardNumber = cardNumber,
            Amount = request.Amount
        }, userId);

        return AdaptPaymentResult(result);
    }

    public async Task<OperationResultDto> PayLoanAsync(string userId, ClientLoanPaymentRequestDto request)
    {
        var loanNumber = await transferRepository.GetOwnedActiveLoanNumberAsync(request.LoanId, userId);
        if (loanNumber is null)
            return OperationResultDto.Fail(InvalidLoanMessage);

        var source = await transferRepository.GetOwnedActiveAccountAsync(request.SourceAccountId, userId);
        if (source is null)
            return OperationResultDto.Fail(InvalidSourceMessage);

        var result = await paymentService.ExecuteLoanPaymentAsync(new LoanPaymentRequestDto
        {
            SourceAccountNumber = source.Number,
            LoanNumber = loanNumber,
            Amount = request.Amount
        }, userId);

        return AdaptPaymentResult(result);
    }

    /// <summary>El cliente ve su propio mensaje de fondos insuficientes (distinto al del cajero).</summary>
    private static OperationResultDto AdaptPaymentResult(OperationResultDto result) =>
        !result.Success && result.Error == PaymentService.InsufficientFundsMessage
            ? OperationResultDto.Fail(PaymentInsufficientFundsMessage)
            : result;

    // ======================= Comunes =======================

    private async Task<TransferPreviewDto> BuildPreviewAsync(PaymentAccountDto destination, decimal amount)
    {
        var names = await userService.GetFullNamesAsync([destination.UserId]);
        return new TransferPreviewDto
        {
            DestinationHolder = names.GetValueOrDefault(destination.UserId) ?? "—",
            DestinationAccountNumber = destination.Number,
            Amount = amount
        };
    }

    private async Task<OperationResultDto> ExecuteTransferAsync(string userId, PaymentAccountDto source,
        PaymentAccountDto destination, decimal amount, TransactionOperation operation, string insufficientFundsMessage)
    {
        var applied = await transferRepository.ApplyTransferAsync(source.Id, destination.Id, amount, operation, userId);
        if (!applied)
        {
            await paymentRepository.RegisterRejectedAsync(source.Id, amount, destination.Number, operation, userId);
            return OperationResultDto.Fail(insufficientFundsMessage);
        }

        logger.LogInformation("Transferencia {Operation} de {Amount} desde {Source} hacia {Destination} por {User}",
            operation, amount, source.Number, destination.Number, userId);

        var date = DateTime.Now;
        try
        {
            var sender = await userService.GetByIdAsync(userId);
            if (sender is not null)
                await emailService.SendAsync(new EmailRequestDto
                {
                    To = sender.Email,
                    Subject = $"Transacción realizada a la cuenta {LastFour(destination.Number)}",
                    Body = Body(sender.FullName,
                        $"Se ha realizado una transacción a la cuenta terminada en {LastFour(destination.Number)}.",
                        $"Monto transferido: RD${amount:N2}", date)
                });

            var receiver = await userService.GetByIdAsync(destination.UserId);
            if (receiver is not null)
                await emailService.SendAsync(new EmailRequestDto
                {
                    To = receiver.Email,
                    Subject = $"Transacción enviada desde la cuenta {LastFour(source.Number)}",
                    Body = Body(receiver.FullName,
                        $"Ha recibido una transacción desde la cuenta terminada en {LastFour(source.Number)}.",
                        $"Monto recibido: RD${amount:N2}", date)
                });
        }
        catch (Exception ex)
        {
            // La transacción no se revierte si falla el correo.
            logger.LogError(ex, "No se pudo enviar una o más notificaciones de la transferencia");
            return new OperationResultDto { Success = true, Message = TransferSuccessMessage, Error = TransferEmailFailedMessage };
        }

        return OperationResultDto.Ok(TransferSuccessMessage);
    }

    private static string Body(string name, string intro, string amountLine, DateTime date) => $"""
        <p>Hola {WebUtility.HtmlEncode(name)},</p>
        <p>{WebUtility.HtmlEncode(intro)}<br>{WebUtility.HtmlEncode(amountLine)}<br>Fecha y hora: {date:dd/MM/yyyy hh:mm:ss tt}</p>
        <p>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</p>
        """;

    private static string LastFour(string value) => value.Length >= 4 ? value[^4..] : value;
}
