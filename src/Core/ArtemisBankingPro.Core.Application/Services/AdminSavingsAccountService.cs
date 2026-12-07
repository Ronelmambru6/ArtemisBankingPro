using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Services;

public class AdminSavingsAccountService(
    ISavingsAccountManagementRepository repository,
    IUserService userService,
    ILogger<AdminSavingsAccountService> logger) : IAdminSavingsAccountService
{
    public const int PageSize = 20;

    // Búsqueda
    public const string ClientNotFoundByIdMessage = "No existe un cliente registrado con esta cédula.";
    public const string ClientWithoutAccountsMessage = "Este cliente no tiene cuentas de ahorro registradas.";

    // Selección de cliente / asignación
    public const string SelectClientMessage = "Debe seleccionar un cliente para continuar.";
    public const string ClientNotFoundMessage = "El cliente seleccionado no existe.";
    public const string ClientInactiveMessage = "Solo se puede asignar cuentas de ahorro a clientes activos.";
    public const string NoPrincipalMessage =
        "El cliente debe tener una cuenta de ahorro principal activa antes de asignarle una cuenta secundaria.";

    // Cancelación
    public const string AccountNotFoundMessage = "La cuenta seleccionada no existe.";
    public const string AccountAlreadyCancelledMessage = "La cuenta seleccionada ya se encuentra cancelada.";
    public const string PrincipalCannotBeCancelledMessage = "Las cuentas principales no pueden ser canceladas.";
    public const string NoPrincipalToReceiveMessage =
        "No es posible cancelar la cuenta porque el cliente no tiene una cuenta principal activa para recibir los fondos.";

    public async Task<OperationResultDto<PagedResultDto<SavingsAccountDto>>> SearchAsync(SavingsAccountSearchDto search, int page, int pageSize = PageSize)
    {
        page = Math.Max(page, 1);
        string? userId = null;
        var byIdentification = !string.IsNullOrWhiteSpace(search.Identification);

        if (byIdentification)
        {
            var client = await userService.GetClientByIdentificationAsync(search.Identification!.Trim());
            if (client is null)
                return OperationResultDto<PagedResultDto<SavingsAccountDto>>.Fail(ClientNotFoundByIdMessage);

            if (!await repository.UserHasAccountsAsync(client.Id))
                return OperationResultDto<PagedResultDto<SavingsAccountDto>>.Fail(ClientWithoutAccountsMessage);

            userId = client.Id;
        }

        // Sin estado elegido: activas por defecto; si se busca por cédula, todas (activas primero).
        SavingsAccountStatus? status = search.Status switch
        {
            "Activas" => SavingsAccountStatus.Active,
            "Canceladas" => SavingsAccountStatus.Cancelled,
            "Todas" => null,
            _ => byIdentification ? null : SavingsAccountStatus.Active
        };

        AccountType? type = search.Type switch
        {
            "Principal" => AccountType.Principal,
            "Secundaria" => AccountType.Secondary,
            _ => null
        };

        var result = await repository.GetPagedAsync(userId, status, type, page, pageSize);
        await FillClientNamesAsync(result.Data);

        return OperationResultDto<PagedResultDto<SavingsAccountDto>>.Ok(result);
    }

    public async Task<IReadOnlyList<ClientWithDebtDto>> GetActiveClientsAsync(string? identification)
    {
        var clients = await userService.GetActiveClientsAsync(identification?.Trim());
        if (clients.Count == 0)
            return [];

        var debts = await repository.GetDebtByClientAsync(clients.Select(c => c.Id).ToList());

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

        if (!await repository.HasActivePrincipalAsync(client.Id))
            return OperationResultDto<UserDto>.Fail(NoPrincipalMessage);

        return OperationResultDto<UserDto>.Ok(client);
    }

    public async Task<OperationResultDto> AssignSecondaryAsync(string clientId, decimal initialBalance, string adminId)
    {
        var validation = await ValidateClientForAssignmentAsync(clientId);
        if (!validation.Success)
            return OperationResultDto.Fail(validation.Error!);

        if (initialBalance < 0)
            return OperationResultDto.Fail("El balance inicial no puede ser negativo.");

        var number = await repository.CreateSecondaryAsync(clientId, initialBalance, adminId);
        logger.LogInformation("Cuenta secundaria {AccountNumber} asignada al cliente {ClientId} por {AdminId}",
            number, clientId, adminId);

        return OperationResultDto.Ok($"Cuenta de ahorro {number} asignada correctamente.");
    }

    public async Task<OperationResultDto<SavingsAccountDto>> AssignSecondaryForApiAsync(
        string? clientId, decimal? initialBalance, string adminId)
    {
        var validation = await ValidateClientForAssignmentAsync(clientId);
        if (!validation.Success)
            return OperationResultDto<SavingsAccountDto>.Fail(validation.Error!);

        if (initialBalance is null or < 0)
            return OperationResultDto<SavingsAccountDto>.Fail("El balance inicial no puede ser negativo.");

        var number = await repository.CreateSecondaryAsync(clientId!, initialBalance.Value, adminId);
        logger.LogInformation("Cuenta secundaria {AccountNumber} asignada al cliente {ClientId} por {AdminId}",
            number, clientId, adminId);

        var account = (await repository.GetByNumberAsync(number))!;
        await FillClientNamesAsync([account]);
        return OperationResultDto<SavingsAccountDto>.Ok(account);
    }

    public async Task<OperationResultDto<SavingsAccountTransactionsDto>> GetTransactionsPageAsync(
        string accountNumber, int page, int pageSize)
    {
        var account = await repository.GetByNumberAsync(accountNumber);
        if (account is null)
            return OperationResultDto<SavingsAccountTransactionsDto>.Fail(AccountNotFoundMessage);

        await FillClientNamesAsync([account]);

        return OperationResultDto<SavingsAccountTransactionsDto>.Ok(new SavingsAccountTransactionsDto
        {
            Account = account,
            Transactions = await repository.GetTransactionsPagedAsync(account.Id, Math.Max(page, 1), pageSize)
        });
    }

    public async Task<OperationResultDto> CancelByNumberAsync(string accountNumber, string adminId)
    {
        var account = await repository.GetByNumberAsync(accountNumber);
        if (account is null)
            return OperationResultDto.Fail(AccountNotFoundMessage);

        return await CancelAsync(account.Id, adminId);
    }

    public async Task<OperationResultDto<SavingsAccountDetailDto>> GetDetailAsync(int id)
    {
        var account = await repository.GetByIdAsync(id);
        if (account is null)
            return OperationResultDto<SavingsAccountDetailDto>.Fail(AccountNotFoundMessage);

        await FillClientNamesAsync([account]);
        var transactions = await repository.GetTransactionsAsync(id);

        return OperationResultDto<SavingsAccountDetailDto>.Ok(new SavingsAccountDetailDto
        {
            Account = account,
            Transactions = transactions
        });
    }

    public async Task<OperationResultDto<SavingsAccountDto>> GetForCancellationAsync(int id)
    {
        var account = await repository.GetByIdAsync(id);
        if (account is null)
            return OperationResultDto<SavingsAccountDto>.Fail(AccountNotFoundMessage);
        if (account.Status == SavingsAccountStatus.Cancelled)
            return OperationResultDto<SavingsAccountDto>.Fail(AccountAlreadyCancelledMessage);
        if (account.Type == AccountType.Principal)
            return OperationResultDto<SavingsAccountDto>.Fail(PrincipalCannotBeCancelledMessage);

        await FillClientNamesAsync([account]);
        return OperationResultDto<SavingsAccountDto>.Ok(account);
    }

    public async Task<OperationResultDto> CancelAsync(int id, string adminId)
    {
        var check = await GetForCancellationAsync(id);
        if (!check.Success)
            return OperationResultDto.Fail(check.Error!);

        var account = check.Data!;
        if (!await repository.HasActivePrincipalAsync(account.UserId))
            return OperationResultDto.Fail(NoPrincipalToReceiveMessage);

        await repository.CancelSecondaryAsync(id, adminId);
        logger.LogInformation("Cuenta secundaria {AccountNumber} cancelada por {AdminId}. Balance transferido: {Balance}",
            account.Number, adminId, account.Balance);

        return OperationResultDto.Ok(account.Balance > 0
            ? $"Cuenta {account.Number} cancelada. Se transfirieron RD$ {account.Balance:N2} a la cuenta principal."
            : $"Cuenta {account.Number} cancelada correctamente.");
    }

    private async Task FillClientNamesAsync(IReadOnlyCollection<SavingsAccountDto> accounts)
    {
        var names = await userService.GetFullNamesAsync(accounts.Select(a => a.UserId).Distinct().ToList());
        foreach (var account in accounts)
            account.ClientName = names.GetValueOrDefault(account.UserId) ?? "—";
    }
}
