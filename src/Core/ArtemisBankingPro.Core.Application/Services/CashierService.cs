using System.Globalization;
using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Cashier;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Services;

public class CashierService(
    ICashierRepository repository,
    IUserService userService,
    IEmailService emailService,
    ILogger<CashierService> logger) : ICashierService
{
    public const string InvalidAccountMessage = "El número de cuenta ingresado no corresponde a una cuenta válida.";
    public const string TargetAccountRequiredMessage = "El número de cuenta destino es requerido.";
    public const string SourceAccountRequiredMessage = "El número de cuenta origen es requerido.";
    public const string DepositAmountRequiredMessage = "El monto a depositar es requerido.";
    public const string WithdrawalAmountRequiredMessage = "El monto a retirar es requerido.";
    public const string InvalidDepositAmountMessage = "El monto a depositar debe ser mayor que cero.";
    public const string InvalidWithdrawalAmountMessage = "El monto a retirar debe ser mayor que cero.";
    public const string InsufficientFundsMessage = "El monto ingresado excede el saldo disponible de la cuenta.";
    public const string DepositEmailFailedMessage =
        "El depósito fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
    public const string WithdrawalEmailFailedMessage =
        "El retiro fue realizado correctamente, pero no fue posible enviar el correo de notificación.";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public Task<CashierIndicatorsDto> GetIndicatorsAsync(string cashierId) =>
        repository.GetIndicatorsAsync(cashierId, DateTime.Today);

    // ---------------- Depósito ----------------

    public async Task<OperationResultDto<CashierOperationPreviewDto>> PrepareDepositAsync(string? accountNumber, decimal? amount)
    {
        var validation = await ValidateAsync(accountNumber, amount, TargetAccountRequiredMessage,
            DepositAmountRequiredMessage, InvalidDepositAmountMessage);
        if (!validation.Success)
            return OperationResultDto<CashierOperationPreviewDto>.Fail(validation.Error!);

        return OperationResultDto<CashierOperationPreviewDto>.Ok(await BuildPreviewAsync(validation.Data!, amount!.Value));
    }

    public async Task<OperationResultDto> DepositAsync(string? accountNumber, decimal? amount, string cashierId)
    {
        var validation = await ValidateAsync(accountNumber, amount, TargetAccountRequiredMessage,
            DepositAmountRequiredMessage, InvalidDepositAmountMessage);
        if (!validation.Success)
            return OperationResultDto.Fail(validation.Error!);

        var account = validation.Data!;
        var now = DateTime.Now;

        if (!await repository.DepositAsync(account.Id, amount!.Value, cashierId, now))
            return OperationResultDto.Fail(InvalidAccountMessage);

        logger.LogInformation(
            "Depósito de {Amount} a la cuenta terminada en {LastFour} realizado por el cajero {CashierId}",
            amount.Value, LastFour(account.Number), cashierId);

        var message = $"Depósito a la cuenta terminada en {LastFour(account.Number)} realizado correctamente.";

        try
        {
            var owner = await userService.GetByIdAsync(account.UserId);
            if (owner is not null)
                await emailService.SendAsync(BuildEmail(owner.Email, owner.FullName, account.Number, amount.Value, now, isDeposit: true));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo del depósito a la cuenta terminada en {LastFour}", LastFour(account.Number));
            return new OperationResultDto { Success = true, Message = message, Error = DepositEmailFailedMessage };
        }

        return OperationResultDto.Ok(message);
    }

    // ---------------- Retiro ----------------

    public async Task<OperationResultDto<CashierOperationPreviewDto>> PrepareWithdrawalAsync(
        string? accountNumber, decimal? amount, string cashierId)
    {
        var validation = await ValidateAsync(accountNumber, amount, SourceAccountRequiredMessage,
            WithdrawalAmountRequiredMessage, InvalidWithdrawalAmountMessage);
        if (!validation.Success)
            return OperationResultDto<CashierOperationPreviewDto>.Fail(validation.Error!);

        var account = validation.Data!;
        if (amount!.Value > account.Balance)
        {
            // El intento queda registrado como RECHAZADO en la cuenta origen, sin tocar el balance.
            await repository.RegisterRejectedWithdrawalAsync(account.Id, amount.Value, cashierId, DateTime.Now);
            logger.LogWarning(
                "Retiro de {Amount} rechazado por fondos insuficientes en la cuenta terminada en {LastFour} (cajero {CashierId})",
                amount.Value, LastFour(account.Number), cashierId);

            return OperationResultDto<CashierOperationPreviewDto>.Fail(InsufficientFundsMessage);
        }

        return OperationResultDto<CashierOperationPreviewDto>.Ok(await BuildPreviewAsync(account, amount.Value));
    }

    public async Task<OperationResultDto> WithdrawAsync(string? accountNumber, decimal? amount, string cashierId)
    {
        var validation = await ValidateAsync(accountNumber, amount, SourceAccountRequiredMessage,
            WithdrawalAmountRequiredMessage, InvalidWithdrawalAmountMessage);
        if (!validation.Success)
            return OperationResultDto.Fail(validation.Error!);

        var account = validation.Data!;
        var now = DateTime.Now;

        var outcome = await repository.WithdrawAsync(account.Id, amount!.Value, cashierId, now);
        if (outcome == WithdrawalOutcome.AccountNotAvailable)
            return OperationResultDto.Fail(InvalidAccountMessage);

        if (outcome == WithdrawalOutcome.InsufficientFunds)
        {
            logger.LogWarning(
                "Retiro de {Amount} rechazado por fondos insuficientes en la cuenta terminada en {LastFour} (cajero {CashierId})",
                amount.Value, LastFour(account.Number), cashierId);
            return OperationResultDto.Fail(InsufficientFundsMessage);
        }

        logger.LogInformation(
            "Retiro de {Amount} de la cuenta terminada en {LastFour} realizado por el cajero {CashierId}",
            amount.Value, LastFour(account.Number), cashierId);

        var message = $"Retiro de la cuenta terminada en {LastFour(account.Number)} realizado correctamente.";

        try
        {
            var owner = await userService.GetByIdAsync(account.UserId);
            if (owner is not null)
                await emailService.SendAsync(BuildEmail(owner.Email, owner.FullName, account.Number, amount.Value, now, isDeposit: false));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo del retiro de la cuenta terminada en {LastFour}", LastFour(account.Number));
            return new OperationResultDto { Success = true, Message = message, Error = WithdrawalEmailFailedMessage };
        }

        return OperationResultDto.Ok(message);
    }

    // ---------------- Auxiliares ----------------

    /// <summary>Campos requeridos, cuenta existente y activa, y monto mayor que cero (en el orden del documento).</summary>
    private async Task<OperationResultDto<SavingsAccountDto>> ValidateAsync(
        string? accountNumber, decimal? amount, string accountRequired, string amountRequired, string invalidAmount)
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
            return OperationResultDto<SavingsAccountDto>.Fail(accountRequired);

        if (amount is null)
            return OperationResultDto<SavingsAccountDto>.Fail(amountRequired);

        var account = await repository.GetActiveAccountByNumberAsync(accountNumber.Trim());
        if (account is null)
            return OperationResultDto<SavingsAccountDto>.Fail(InvalidAccountMessage);

        if (amount <= 0)
            return OperationResultDto<SavingsAccountDto>.Fail(invalidAmount);

        return OperationResultDto<SavingsAccountDto>.Ok(account);
    }

    private async Task<CashierOperationPreviewDto> BuildPreviewAsync(SavingsAccountDto account, decimal amount)
    {
        var names = await userService.GetFullNamesAsync([account.UserId]);

        return new CashierOperationPreviewDto
        {
            HolderName = names.GetValueOrDefault(account.UserId) ?? "—",
            AccountNumber = account.Number,
            Amount = amount
        };
    }

    private static string LastFour(string number) => number.Length >= 4 ? number[^4..] : number;

    private static EmailRequestDto BuildEmail(
        string to, string fullName, string accountNumber, decimal amount, DateTime when, bool isDeposit)
    {
        var lastFour = LastFour(accountNumber);
        var name = WebUtility.HtmlEncode(fullName);
        var date = when.ToString("dd/MM/yyyy", Culture);
        var time = when.ToString("hh:mm:ss tt", Culture);

        return new EmailRequestDto
        {
            To = to,
            Subject = isDeposit
                ? $"Depósito realizado a su cuenta {lastFour}"
                : $"Retiro realizado desde su cuenta {lastFour}",
            Body = $"""
                <p>Hola {name},</p>
                <p>Se ha realizado un {(isDeposit ? "depósito a" : "retiro desde")} su cuenta terminada en {lastFour}.</p>
                <p>
                    {(isDeposit ? "Monto depositado" : "Monto retirado")}: RD${amount.ToString("N2", Culture)}<br />
                    Fecha: {date}<br />
                    Hora: {time}
                </p>
                <p>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</p>
                """
        };
    }
}
