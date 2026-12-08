using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface ISavingsAccountManagementRepository
{
    /// <param name="status">null = todas (activas primero).</param>
    /// <param name="type">null = principales y secundarias.</param>
    Task<PagedResultDto<SavingsAccountDto>> GetPagedAsync(
        string? userId, SavingsAccountStatus? status, AccountType? type, int page, int pageSize);

    Task<bool> UserHasAccountsAsync(string userId);
    Task<bool> HasActivePrincipalAsync(string userId);
    Task<SavingsAccountDto?> GetByIdAsync(int id);
    Task<IReadOnlyList<AccountTransactionDto>> GetTransactionsAsync(int accountId);

    Task<SavingsAccountDto?> GetByNumberAsync(string number);

    /// <summary>Transacciones de la cuenta, de la más reciente a la más antigua, paginadas.</summary>
    Task<PagedResultDto<AccountTransactionDto>> GetTransactionsPagedAsync(int accountId, int page, int pageSize);

    Task<string> CreateSecondaryAsync(string userId, decimal initialBalance, string adminId);

    /// <summary>Transfiere el balance a la principal (DÉBITO + CRÉDITO), deja la cuenta en 0 y la cancela.</summary>
    Task CancelSecondaryAsync(int accountId, string adminId);

    /// <summary>Deuda por cliente: pendiente de préstamos activos + deuda de tarjetas activas.</summary>
    Task<IReadOnlyDictionary<string, decimal>> GetDebtByClientAsync(IReadOnlyCollection<string> clientIds);
}
