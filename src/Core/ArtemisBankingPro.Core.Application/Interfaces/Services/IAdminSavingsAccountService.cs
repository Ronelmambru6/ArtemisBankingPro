using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Dtos.Users;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IAdminSavingsAccountService
{
    Task<OperationResultDto<PagedResultDto<SavingsAccountDto>>> SearchAsync(SavingsAccountSearchDto search, int page, int pageSize = 20);
    Task<IReadOnlyList<ClientWithDebtDto>> GetActiveClientsAsync(string? identification);

    /// <summary>Valida que el cliente exista, esté activo y tenga cuenta principal activa.</summary>
    Task<OperationResultDto<UserDto>> ValidateClientForAssignmentAsync(string? clientId);

    Task<OperationResultDto> AssignSecondaryAsync(string clientId, decimal initialBalance, string adminId);

    /// <summary>Igual que <see cref="AssignSecondaryAsync"/> pero devuelve la cuenta creada (Web API).</summary>
    Task<OperationResultDto<SavingsAccountDto>> AssignSecondaryForApiAsync(string? clientId, decimal? initialBalance, string adminId);

    /// <summary>Cuenta y su historial de transacciones paginado (Web API). La cuenta se busca por su número.</summary>
    Task<OperationResultDto<SavingsAccountTransactionsDto>> GetTransactionsPageAsync(string accountNumber, int page, int pageSize);

    /// <summary>Cancela la cuenta secundaria identificada por su número (Web API).</summary>
    Task<OperationResultDto> CancelByNumberAsync(string accountNumber, string adminId);

    Task<OperationResultDto<SavingsAccountDetailDto>> GetDetailAsync(int id);
    Task<OperationResultDto<SavingsAccountDto>> GetForCancellationAsync(int id);
    Task<OperationResultDto> CancelAsync(int id, string adminId);
}
