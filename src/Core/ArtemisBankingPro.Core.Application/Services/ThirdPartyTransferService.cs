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

public class ThirdPartyTransferService(
    ICashierRepository cashierRepository,
    IThirdPartyTransferRepository repository,
    IUserService userService,
    IEmailService emailService,
    ILogger<ThirdPartyTransferService> logger) : IThirdPartyTransferService
{
    public const string OriginRequiredMessage = "El número de cuenta origen es requerido.";
    public const string DestinationRequiredMessage = "El número de cuenta destino es requerido.";
    public const string AmountRequiredMessage = "El monto de la transacción es requerido.";
    public const string InvalidOriginMessage = "El número de cuenta origen ingresado no corresponde a una cuenta válida.";
    public const string InvalidDestinationMessage = "El número de cuenta destino ingresado no corresponde a una cuenta válida.";
    public const string SameAccountMessage = "La cuenta origen y la cuenta destino no pueden ser la misma.";
    public const string InvalidAmountMessage = "El monto de la transacción debe ser mayor que cero.";
    public const string InsufficientFundsMessage = "El monto ingresado excede el saldo disponible de la cuenta.";
    public const string EmailFailedMessage =
        "La transacción fue realizada correctamente, pero no fue posible enviar una o más notificaciones por correo.";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private sealed record Validated(SavingsAccountDto Origin, SavingsAccountDto Destination);

    public async Task<OperationResultDto<ThirdPartyTransferPreviewDto>> PrepareAsync(
        string? originNumber, string? destinationNumber, decimal? amount, string cashierId)
    {
        var validation = await ValidateAsync(originNumber, destinationNumber, amount);
        if (!validation.Success)
            return OperationResultDto<ThirdPartyTransferPreviewDto>.Fail(validation.Error!);

        var (origin, destination) = (validation.Data!.Origin, validation.Data.Destination);

        if (amount!.Value > origin.Balance)
        {
            // El intento queda registrado como RECHAZADO en la cuenta origen, sin tocar balances.
            await repository.RegisterRejectedAsync(origin.Id, destination.Number, amount.Value, cashierId, DateTime.Now);
            logger.LogWarning(
                "Transacción de {Amount} rechazada por fondos insuficientes en la cuenta terminada en {LastFour} (cajero {CashierId})",
                amount.Value, LastFour(origin.Number), cashierId);

            return OperationResultDto<ThirdPartyTransferPreviewDto>.Fail(InsufficientFundsMessage);
        }

        var names = await userService.GetFullNamesAsync([origin.UserId, destination.UserId]);

        return OperationResultDto<ThirdPartyTransferPreviewDto>.Ok(new ThirdPartyTransferPreviewDto
        {
            OriginHolderName = names.GetValueOrDefault(origin.UserId) ?? "—",
            OriginAccountNumber = origin.Number,
            DestinationHolderName = names.GetValueOrDefault(destination.UserId) ?? "—",
            DestinationAccountNumber = destination.Number,
            Amount = amount.Value
        });
    }

    public async Task<OperationResultDto> ExecuteAsync(
        string? originNumber, string? destinationNumber, decimal? amount, string cashierId)
    {
        var validation = await ValidateAsync(originNumber, destinationNumber, amount);
        if (!validation.Success)
            return OperationResultDto.Fail(validation.Error!);

        var (origin, destination) = (validation.Data!.Origin, validation.Data.Destination);
        var now = DateTime.Now;

        var outcome = await repository.TransferAsync(origin.Id, destination.Id, amount!.Value, cashierId, now);
        if (outcome == ThirdPartyTransferOutcome.AccountNotAvailable)
            return OperationResultDto.Fail(InvalidDestinationMessage);

        if (outcome == ThirdPartyTransferOutcome.InsufficientFunds)
        {
            logger.LogWarning(
                "Transacción de {Amount} rechazada por fondos insuficientes en la cuenta terminada en {LastFour} (cajero {CashierId})",
                amount.Value, LastFour(origin.Number), cashierId);
            return OperationResultDto.Fail(InsufficientFundsMessage);
        }

        logger.LogInformation(
            "Transacción de {Amount} de la cuenta terminada en {OriginLastFour} a la cuenta terminada en {DestinationLastFour} realizada por el cajero {CashierId}",
            amount.Value, LastFour(origin.Number), LastFour(destination.Number), cashierId);

        var message = $"Transacción a la cuenta terminada en {LastFour(destination.Number)} realizada correctamente.";

        // Cada correo se intenta por separado: un fallo no revierte la transacción ni impide el otro envío.
        var originSent = await TrySendAsync(origin, destination, amount.Value, now, isOrigin: true);
        var destinationSent = await TrySendAsync(origin, destination, amount.Value, now, isOrigin: false);

        return originSent && destinationSent
            ? OperationResultDto.Ok(message)
            : new OperationResultDto { Success = true, Message = message, Error = EmailFailedMessage };
    }

    // ---------------- Auxiliares ----------------

    /// <summary>Campos requeridos, cuentas activas, cuentas distintas y monto mayor que cero (en el orden del documento).</summary>
    private async Task<OperationResultDto<Validated>> ValidateAsync(string? originNumber, string? destinationNumber, decimal? amount)
    {
        if (string.IsNullOrWhiteSpace(originNumber))
            return OperationResultDto<Validated>.Fail(OriginRequiredMessage);
        if (string.IsNullOrWhiteSpace(destinationNumber))
            return OperationResultDto<Validated>.Fail(DestinationRequiredMessage);
        if (amount is null)
            return OperationResultDto<Validated>.Fail(AmountRequiredMessage);

        var origin = await cashierRepository.GetActiveAccountByNumberAsync(originNumber.Trim());
        if (origin is null)
            return OperationResultDto<Validated>.Fail(InvalidOriginMessage);

        var destination = await cashierRepository.GetActiveAccountByNumberAsync(destinationNumber.Trim());
        if (destination is null)
            return OperationResultDto<Validated>.Fail(InvalidDestinationMessage);

        if (origin.Id == destination.Id)
            return OperationResultDto<Validated>.Fail(SameAccountMessage);

        if (amount <= 0)
            return OperationResultDto<Validated>.Fail(InvalidAmountMessage);

        return OperationResultDto<Validated>.Ok(new Validated(origin, destination));
    }

    private async Task<bool> TrySendAsync(
        SavingsAccountDto origin, SavingsAccountDto destination, decimal amount, DateTime when, bool isOrigin)
    {
        var account = isOrigin ? origin : destination;
        try
        {
            var owner = await userService.GetByIdAsync(account.UserId);
            if (owner is null)
                return true;

            await emailService.SendAsync(BuildEmail(owner.Email, owner.FullName, origin.Number, destination.Number, amount, when, isOrigin));
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "No se pudo enviar el correo de la transacción al titular de la cuenta terminada en {LastFour}",
                LastFour(account.Number));
            return false;
        }
    }

    private static string LastFour(string number) => number.Length >= 4 ? number[^4..] : number;

    private static EmailRequestDto BuildEmail(
        string to, string fullName, string originNumber, string destinationNumber, decimal amount, DateTime when, bool isOrigin)
    {
        var originFour = LastFour(originNumber);
        var destinationFour = LastFour(destinationNumber);
        var name = WebUtility.HtmlEncode(fullName);
        var date = when.ToString("dd/MM/yyyy", Culture);
        var time = when.ToString("hh:mm:ss tt", Culture);

        return new EmailRequestDto
        {
            To = to,
            Subject = isOrigin
                ? $"Transacción realizada a la cuenta {destinationFour}"
                : $"Transacción enviada desde la cuenta {originFour}",
            Body = $"""
                <p>Hola {name},</p>
                <p>{(isOrigin ? "Se ha realizado una transacción desde su cuenta." : "Ha recibido una transacción en su cuenta.")}</p>
                <p>
                    {(isOrigin ? "Monto transferido" : "Monto recibido")}: RD${amount.ToString("N2", Culture)}<br />
                    Cuenta origen (últimos 4 dígitos): {originFour}<br />
                    Cuenta destino (últimos 4 dígitos): {destinationFour}<br />
                    Fecha: {date}<br />
                    Hora: {time}
                </p>
                <p>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</p>
                """
        };
    }
}
