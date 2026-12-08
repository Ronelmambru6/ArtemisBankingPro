using System.Globalization;
using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.OwnTransfer;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Services;

public class OwnTransferService(
    IOwnTransferRepository repository,
    IUserService userService,
    IEmailService emailService,
    ILogger<OwnTransferService> logger) : IOwnTransferService
{
    public const string NotEnoughAccountsMessage =
        "Debe tener al menos dos cuentas de ahorro activas para realizar una transferencia entre cuentas.";
    public const string OriginRequiredMessage = "La cuenta de origen es requerida.";
    public const string DestinationRequiredMessage = "La cuenta de destino es requerida.";
    public const string AmountRequiredMessage = "El monto a transferir es requerido.";
    public const string InvalidAccountMessage = "La cuenta seleccionada no es válida.";
    public const string OriginInactiveMessage = "La cuenta de origen seleccionada no se encuentra activa.";
    public const string DestinationInactiveMessage = "La cuenta de destino seleccionada no se encuentra activa.";
    public const string SameAccountMessage = "La cuenta de origen y la cuenta de destino no pueden ser la misma.";
    public const string InvalidAmountMessage = "El monto a transferir debe ser mayor que cero.";
    public const string InsufficientFundsMessage = "No dispone del monto requerido en la cuenta seleccionada.";
    public const string SuccessMessage = "Transferencia entre cuentas realizada correctamente.";
    public const string EmailFailedMessage =
        "La transferencia fue realizada correctamente, pero no fue posible enviar el correo de notificación.";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private sealed record Validated(OwnTransferAccountDto Origin, OwnTransferAccountDto Destination);

    public Task<IReadOnlyList<OwnTransferAccountDto>> GetAccountsAsync(string clientId) =>
        repository.GetActiveAccountsAsync(clientId);

    public async Task<OperationResultDto<OwnTransferPreviewDto>> PrepareAsync(
        string clientId, int? originId, int? destinationId, decimal? amount)
    {
        var validation = await ValidateAsync(clientId, originId, destinationId, amount);
        if (!validation.Success)
            return OperationResultDto<OwnTransferPreviewDto>.Fail(validation.Error!);

        var (origin, destination) = (validation.Data!.Origin, validation.Data.Destination);

        if (amount!.Value > origin.Balance)
        {
            // El intento queda registrado como RECHAZADO en la cuenta origen, sin tocar balances.
            await repository.RegisterRejectedAsync(origin.Id, destination.Number, amount.Value, clientId, DateTime.Now);
            logger.LogWarning(
                "Transferencia propia de {Amount} rechazada por fondos insuficientes en la cuenta terminada en {LastFour}",
                amount.Value, LastFour(origin.Number));

            return OperationResultDto<OwnTransferPreviewDto>.Fail(InsufficientFundsMessage);
        }

        return OperationResultDto<OwnTransferPreviewDto>.Ok(new OwnTransferPreviewDto
        {
            OriginAccountId = origin.Id,
            OriginAccountNumber = origin.Number,
            DestinationAccountId = destination.Id,
            DestinationAccountNumber = destination.Number,
            Amount = amount.Value
        });
    }

    public async Task<OperationResultDto> ExecuteAsync(string clientId, int? originId, int? destinationId, decimal? amount)
    {
        var validation = await ValidateAsync(clientId, originId, destinationId, amount);
        if (!validation.Success)
            return OperationResultDto.Fail(validation.Error!);

        var (origin, destination) = (validation.Data!.Origin, validation.Data.Destination);
        var now = DateTime.Now;

        var outcome = await repository.TransferAsync(origin.Id, destination.Id, amount!.Value, clientId, now);
        if (outcome == OwnTransferOutcome.AccountNotAvailable)
            return OperationResultDto.Fail(InvalidAccountMessage);

        if (outcome == OwnTransferOutcome.InsufficientFunds)
        {
            logger.LogWarning(
                "Transferencia propia de {Amount} rechazada por fondos insuficientes en la cuenta terminada en {LastFour}",
                amount.Value, LastFour(origin.Number));
            return OperationResultDto.Fail(InsufficientFundsMessage);
        }

        logger.LogInformation(
            "Transferencia propia de {Amount} de la cuenta terminada en {OriginLastFour} a la cuenta terminada en {DestinationLastFour}",
            amount.Value, LastFour(origin.Number), LastFour(destination.Number));

        try
        {
            var owner = await userService.GetByIdAsync(clientId);
            if (owner is not null)
                await emailService.SendAsync(BuildEmail(owner.Email, owner.FullName, origin.Number, destination.Number, amount.Value, now));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de la transferencia entre cuentas propias");
            return new OperationResultDto { Success = true, Message = SuccessMessage, Error = EmailFailedMessage };
        }

        return OperationResultDto.Ok(SuccessMessage);
    }

    // ---------------- Auxiliares ----------------

    private async Task<OperationResultDto<Validated>> ValidateAsync(
        string clientId, int? originId, int? destinationId, decimal? amount)
    {
        if ((await repository.GetActiveAccountsAsync(clientId)).Count < 2)
            return OperationResultDto<Validated>.Fail(NotEnoughAccountsMessage);

        if (originId is null)
            return OperationResultDto<Validated>.Fail(OriginRequiredMessage);
        if (destinationId is null)
            return OperationResultDto<Validated>.Fail(DestinationRequiredMessage);
        if (amount is null)
            return OperationResultDto<Validated>.Fail(AmountRequiredMessage);

        var origin = await repository.GetAccountAsync(originId.Value);
        if (origin is null || origin.UserId != clientId)
            return OperationResultDto<Validated>.Fail(InvalidAccountMessage);

        var destination = await repository.GetAccountAsync(destinationId.Value);
        if (destination is null || destination.UserId != clientId)
            return OperationResultDto<Validated>.Fail(InvalidAccountMessage);

        if (origin.Status != SavingsAccountStatus.Active)
            return OperationResultDto<Validated>.Fail(OriginInactiveMessage);
        if (destination.Status != SavingsAccountStatus.Active)
            return OperationResultDto<Validated>.Fail(DestinationInactiveMessage);

        if (origin.Id == destination.Id)
            return OperationResultDto<Validated>.Fail(SameAccountMessage);

        if (amount <= 0)
            return OperationResultDto<Validated>.Fail(InvalidAmountMessage);

        return OperationResultDto<Validated>.Ok(new Validated(origin, destination));
    }

    private static string LastFour(string number) => number.Length >= 4 ? number[^4..] : number;

    private static EmailRequestDto BuildEmail(
        string to, string fullName, string originNumber, string destinationNumber, decimal amount, DateTime when) => new()
    {
        To = to,
        Subject = "Transferencia entre cuentas realizada",
        Body = $"""
            <p>Hola {WebUtility.HtmlEncode(fullName)},</p>
            <p>Se ha realizado una transferencia entre sus cuentas de ahorro.</p>
            <p>
                Cuenta origen terminada en: {LastFour(originNumber)}<br />
                Cuenta destino terminada en: {LastFour(destinationNumber)}<br />
                Monto transferido: RD${amount.ToString("N2", Culture)}<br />
                Fecha: {when.ToString("dd/MM/yyyy", Culture)}<br />
                Hora: {when.ToString("hh:mm:ss tt", Culture)}
            </p>
            <p>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</p>
            """
    };
}
