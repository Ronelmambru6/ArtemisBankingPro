using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Dtos.Users;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IAdminCreditCardService
{
    Task<OperationResultDto<PagedResultDto<CreditCardListItemDto>>> SearchAsync(CreditCardSearchDto search, int page, int pageSize = 20);

    /// <summary>Deuda promedio de los clientes activos (RD$0.00 si no hay clientes activos).</summary>
    Task<decimal> GetAverageDebtAsync();

    /// <summary>Todos los clientes activos con su deuda total.</summary>
    Task<IReadOnlyList<ClientWithDebtDto>> GetActiveClientsAsync(string? identification);

    /// <summary>Valida que se haya elegido un cliente existente y activo.</summary>
    Task<OperationResultDto<UserDto>> ValidateClientForAssignmentAsync(string? clientId);

    /// <summary>Valida, crea la tarjeta y notifica por correo (si el correo falla, la tarjeta se mantiene).</summary>
    Task<OperationResultDto> AssignAsync(string? clientId, decimal? creditLimit, string adminId);

    /// <summary>Igual que <see cref="AssignAsync"/> pero devuelve la tarjeta creada (Web API).</summary>
    Task<OperationResultDto<CreditCardListItemDto>> AssignForApiAsync(string? clientId, decimal? creditLimit, string adminId);

    Task<OperationResultDto<CreditCardDetailDto>> GetDetailAsync(int id);
    Task<OperationResultDto<CreditCardListItemDto>> GetForEditAsync(int id);
    Task<OperationResultDto> UpdateLimitAsync(int id, decimal? newLimit);
    Task<OperationResultDto<CreditCardListItemDto>> GetForCancellationAsync(int id);
    Task<OperationResultDto> CancelAsync(int id);
}
