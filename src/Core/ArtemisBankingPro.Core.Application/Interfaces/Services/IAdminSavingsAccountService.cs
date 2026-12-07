using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Dtos.Users;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IAdminSavingsAccountService
{
    Task<OperationResultDto<PagedResultDto<SavingsAccountDto>>> SearchAsync(SavingsAccountSearchDto search, int page);
    Task<IReadOnlyList<ClientWithDebtDto>> GetActiveClientsAsync(string? identification);

    /// <summary>Valida que el cliente exista, esté activo y tenga cuenta principal activa.</summary>
    Task<OperationResultDto<UserDto>> ValidateClientForAssignmentAsync(string? clientId);

    Task<OperationResultDto> AssignSecondaryAsync(string clientId, decimal initialBalance, string adminId);

    Task<OperationResultDto<SavingsAccountDetailDto>> GetDetailAsync(int id);
    Task<OperationResultDto<SavingsAccountDto>> GetForCancellationAsync(int id);
    Task<OperationResultDto> CancelAsync(int id, string adminId);
}
