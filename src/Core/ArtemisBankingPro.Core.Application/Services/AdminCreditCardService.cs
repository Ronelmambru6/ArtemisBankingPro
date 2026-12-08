using System.Globalization;
using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Services;

public class AdminCreditCardService(
    ICreditCardManagementRepository repository,
    ISavingsAccountManagementRepository accountRepository,
    IDashboardRepository dashboardRepository,
    IUserService userService,
    IEmailService emailService,
    ILogger<AdminCreditCardService> logger) : IAdminCreditCardService
{
    public const int PageSize = 20;

    // Búsqueda
    public const string ClientNotFoundByIdMessage = "No existe un cliente registrado con esta cédula.";
    public const string ClientWithoutCardsMessage = "Este cliente no tiene tarjetas de crédito registradas.";

    // Selección de cliente / asignación
    public const string SelectClientMessage = "Debe seleccionar un cliente para continuar.";
    public const string ClientNotFoundMessage = "El cliente seleccionado no existe.";
    public const string ClientInactiveMessage = "Solo se puede asignar tarjetas de crédito a clientes activos.";
    public const string InvalidCreditLimitMessage = "El límite de crédito debe ser mayor que cero.";
    public const string CardEmailFailedMessage =
        "La tarjeta fue creada correctamente, pero no fue posible enviar el correo de notificación.";

    // Edición
    public const string CardNotFoundMessage = "La tarjeta seleccionada no existe.";
    public const string CardCancelledMessage = "No se puede modificar una tarjeta cancelada.";
    public const string LimitRequiredMessage = "El límite de la tarjeta es requerido.";
    public const string InvalidLimitMessage = "El límite de la tarjeta debe ser mayor que cero.";
    public const string LimitBelowDebtMessage = "El límite de la tarjeta no puede ser inferior al monto adeudado actualmente.";
    public const string LimitEmailFailedMessage =
        "El límite fue actualizado correctamente, pero no fue posible enviar el correo de notificación.";

    // Cancelación
    public const string CardAlreadyCancelledMessage = "La tarjeta seleccionada ya se encuentra cancelada.";
    public const string PendingDebtMessage =
        "Para cancelar esta tarjeta, el cliente debe saldar la totalidad de la deuda pendiente.";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    // ---------------- Listado ----------------

    public async Task<OperationResultDto<PagedResultDto<CreditCardListItemDto>>> SearchAsync(CreditCardSearchDto search, int page, int pageSize = PageSize)
    {
        page = Math.Max(page, 1);
        string? userId = null;
        var byIdentification = !string.IsNullOrWhiteSpace(search.Identification);

        if (byIdentification)
        {
            var client = await userService.GetClientByIdentificationAsync(search.Identification!.Trim());
            if (client is null)
                return OperationResultDto<PagedResultDto<CreditCardListItemDto>>.Fail(ClientNotFoundByIdMessage);

            if (!await repository.UserHasCardsAsync(client.Id))
                return OperationResultDto<PagedResultDto<CreditCardListItemDto>>.Fail(ClientWithoutCardsMessage);

            userId = client.Id;
        }

        // Sin estado elegido: activas por defecto; si se busca por cédula, todas (activas primero).
        CreditCardStatus? status = search.Status switch
        {
            "Activas" => CreditCardStatus.Active,
            "Canceladas" => CreditCardStatus.Cancelled,
            "Todas" => null,
            _ => byIdentification ? null : CreditCardStatus.Active
        };

        var activeFirst = byIdentification && status is null;

        var result = await repository.GetPagedAsync(userId, status, activeFirst, page, pageSize);
        await FillClientNamesAsync(result.Data);

        return OperationResultDto<PagedResultDto<CreditCardListItemDto>>.Ok(result);
    }

    // ---------------- Asignar tarjeta ----------------

    public async Task<decimal> GetAverageDebtAsync()
    {
        var clientIds = await userService.GetActiveClientIdsAsync();
        if (clientIds.Count == 0)
            return 0m;

        var total = await dashboardRepository.GetTotalDebtAsync(clientIds);
        return total / clientIds.Count;
    }

    public async Task<IReadOnlyList<ClientWithDebtDto>> GetActiveClientsAsync(string? identification)
    {
        var clients = await userService.GetActiveClientsAsync(identification?.Trim());
        if (clients.Count == 0)
            return [];

        var debts = await accountRepository.GetDebtByClientAsync(clients.Select(c => c.Id).ToList());

        return clients.Select(c => new ClientWithDebtDto
        {
            Id = c.Id,
            Identification = c.Identification,
            FullName = c.FullName,
            Email = c.Email,
            TotalDebt = debts.GetValueOrDefault(c.Id)
        }).ToList();
    }

    public async Task<OperationResultDto<UserDto>> ValidateClientForAssignmentAsync(string? clientId)
    {
        if (string.IsNullOrWhiteSpace(clientId))
            return OperationResultDto<UserDto>.Fail(SelectClientMessage);

        var client = await userService.GetByIdAsync(clientId);
        if (client is null || client.Role != nameof(Roles.Cliente))
            return OperationResultDto<UserDto>.Fail(ClientNotFoundMessage);

        if (!client.IsActive)
            return OperationResultDto<UserDto>.Fail(ClientInactiveMessage);

        return OperationResultDto<UserDto>.Ok(client);
    }

    public async Task<OperationResultDto> AssignAsync(string? clientId, decimal? creditLimit, string adminId) =>
        (await AssignCoreAsync(clientId, creditLimit, adminId)).Result;

    public async Task<OperationResultDto<CreditCardListItemDto>> AssignForApiAsync(
        string? clientId, decimal? creditLimit, string adminId)
    {
        var (result, created) = await AssignCoreAsync(clientId, creditLimit, adminId);
        if (!result.Success)
            return OperationResultDto<CreditCardListItemDto>.Fail(result.Error!);

        var card = (await repository.GetByIdAsync(created!.Id))!;
        await FillClientNamesAsync([card]);
        return OperationResultDto<CreditCardListItemDto>.Ok(card, result.Message);
    }

    private async Task<(OperationResultDto Result, CreditCardCreatedDto? Created)> AssignCoreAsync(
        string? clientId, decimal? creditLimit, string adminId)
    {
        var validation = await ValidateClientForAssignmentAsync(clientId);
        if (!validation.Success)
            return (OperationResultDto.Fail(validation.Error!), null);

        if (creditLimit is null or <= 0)
            return (OperationResultDto.Fail(InvalidCreditLimitMessage), null);

        var client = validation.Data!;
        var created = await repository.CreateAsync(new NewCreditCardDto
        {
            ClientId = client.Id,
            AdminId = adminId,
            CreditLimit = creditLimit.Value,
            CreatedAt = DateTime.Now
        });

        // Solo los últimos 4 dígitos en logs y correos; nunca el número completo ni el CVC.
        logger.LogInformation(
            "Tarjeta terminada en {LastFour} asignada al cliente {ClientId} por {AdminId}. Límite {CreditLimit}",
            created.LastFourDigits, client.Id, adminId, creditLimit.Value);

        var message = $"Tarjeta terminada en {created.LastFourDigits} asignada correctamente.";

        try
        {
            await emailService.SendAsync(BuildAssignedEmail(client, created, creditLimit.Value));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de asignación de la tarjeta terminada en {LastFour}", created.LastFourDigits);
            return (new OperationResultDto { Success = true, Message = message, Error = CardEmailFailedMessage }, created);
        }

        return (OperationResultDto.Ok(message), created);
    }

    // ---------------- Detalles ----------------

    public async Task<OperationResultDto<CreditCardDetailDto>> GetDetailAsync(int id)
    {
        var card = await repository.GetByIdAsync(id);
        if (card is null)
            return OperationResultDto<CreditCardDetailDto>.Fail(CardNotFoundMessage);

        await FillClientNamesAsync([card]);

        return OperationResultDto<CreditCardDetailDto>.Ok(new CreditCardDetailDto
        {
            Card = card,
            Consumptions = await repository.GetConsumptionsAsync(id)
        });
    }

    // ---------------- Editar límite ----------------

    public async Task<OperationResultDto<CreditCardListItemDto>> GetForEditAsync(int id)
    {
        var card = await repository.GetByIdAsync(id);
        if (card is null)
            return OperationResultDto<CreditCardListItemDto>.Fail(CardNotFoundMessage);
        if (card.Status == CreditCardStatus.Cancelled)
            return OperationResultDto<CreditCardListItemDto>.Fail(CardCancelledMessage);

        await FillClientNamesAsync([card]);
        return OperationResultDto<CreditCardListItemDto>.Ok(card);
    }

    public async Task<OperationResultDto> UpdateLimitAsync(int id, decimal? newLimit)
    {
        var check = await GetForEditAsync(id);
        if (!check.Success)
            return OperationResultDto.Fail(check.Error!);

        if (newLimit is null)
            return OperationResultDto.Fail(LimitRequiredMessage);
        if (newLimit <= 0)
            return OperationResultDto.Fail(InvalidLimitMessage);

        var card = check.Data!;
        if (newLimit < card.Debt)
            return OperationResultDto.Fail(LimitBelowDebtMessage);

        await repository.UpdateLimitAsync(id, newLimit.Value);

        logger.LogInformation(
            "Límite de la tarjeta terminada en {LastFour} modificado de {PreviousLimit} a {NewLimit}",
            card.LastFourDigits, card.CreditLimit, newLimit.Value);

        var message = $"Límite de la tarjeta terminada en {card.LastFourDigits} actualizado correctamente.";

        try
        {
            var client = await userService.GetByIdAsync(card.UserId);
            if (client is not null)
                await emailService.SendAsync(BuildLimitEmail(client, card.LastFourDigits, newLimit.Value));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de modificación de límite de la tarjeta terminada en {LastFour}", card.LastFourDigits);
            return new OperationResultDto { Success = true, Message = message, Error = LimitEmailFailedMessage };
        }

        return OperationResultDto.Ok(message);
    }

    // ---------------- Cancelar ----------------

    public async Task<OperationResultDto<CreditCardListItemDto>> GetForCancellationAsync(int id)
    {
        var card = await repository.GetByIdAsync(id);
        if (card is null)
            return OperationResultDto<CreditCardListItemDto>.Fail(CardNotFoundMessage);
        if (card.Status == CreditCardStatus.Cancelled)
            return OperationResultDto<CreditCardListItemDto>.Fail(CardAlreadyCancelledMessage);

        await FillClientNamesAsync([card]);
        return OperationResultDto<CreditCardListItemDto>.Ok(card);
    }

    public async Task<OperationResultDto> CancelAsync(int id)
    {
        var check = await GetForCancellationAsync(id);
        if (!check.Success)
            return OperationResultDto.Fail(check.Error!);

        var card = check.Data!;
        if (card.Debt > 0)
        {
            logger.LogWarning("Cancelación rechazada: la tarjeta terminada en {LastFour} tiene deuda pendiente", card.LastFourDigits);
            return OperationResultDto.Fail(PendingDebtMessage);
        }

        await repository.CancelAsync(id);
        logger.LogInformation("Tarjeta terminada en {LastFour} del cliente {ClientId} cancelada", card.LastFourDigits, card.UserId);

        return OperationResultDto.Ok($"Tarjeta terminada en {card.LastFourDigits} cancelada correctamente.");
    }

    // ---------------- Auxiliares ----------------

    private async Task FillClientNamesAsync(IReadOnlyCollection<CreditCardListItemDto> cards)
    {
        if (cards.Count == 0)
            return;

        var names = await userService.GetFullNamesAsync(cards.Select(c => c.UserId).Distinct().ToList());
        foreach (var card in cards)
            card.ClientName = names.GetValueOrDefault(card.UserId) ?? "—";
    }

    private static string Money(decimal value) => value.ToString("N2", Culture);

    private static EmailRequestDto BuildAssignedEmail(UserDto client, CreditCardCreatedDto card, decimal limit) => new()
    {
        To = client.Email,
        Subject = "Nueva tarjeta de crédito asignada",
        Body = $"""
            <p>Hola {WebUtility.HtmlEncode(client.FullName)},</p>
            <p>Se ha asignado una nueva tarjeta de crédito a su cuenta.</p>
            <p>
                Tarjeta terminada en: {card.LastFourDigits}<br />
                Límite aprobado: RD${Money(limit)}<br />
                Fecha de expiración: {card.ExpirationDate.ToExpirationLabel()}<br />
                Fecha de asignación: {DateTime.Now:dd/MM/yyyy}
            </p>
            <p>Por seguridad, no comparta la información de su tarjeta con terceros.</p>
            """
    };

    private static EmailRequestDto BuildLimitEmail(UserDto client, string lastFour, decimal newLimit) => new()
    {
        To = client.Email,
        Subject = "Modificación de límite de tarjeta",
        Body = $"""
            <p>Hola {WebUtility.HtmlEncode(client.FullName)},</p>
            <p>El límite de su tarjeta de crédito terminada en {lastFour} ha sido actualizado.</p>
            <p>
                Nuevo límite aprobado: RD${Money(newLimit)}<br />
                Fecha de modificación: {DateTime.Now:dd/MM/yyyy}
            </p>
            <p>Si usted no reconoce esta modificación, comuníquese con la entidad bancaria.</p>
            """
    };
}
