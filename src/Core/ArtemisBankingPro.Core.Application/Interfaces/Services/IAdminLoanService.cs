using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Loan;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Dtos.Users;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IAdminLoanService
{
    Task<OperationResultDto<PagedResultDto<LoanListItemDto>>> SearchAsync(LoanSearchDto search, int page);

    /// <summary>Deuda promedio de los clientes activos (RD$0.00 si no hay clientes activos).</summary>
    Task<decimal> GetAverageDebtAsync();

    /// <summary>Clientes activos sin préstamo activo, con su deuda total.</summary>
    Task<IReadOnlyList<ClientWithDebtDto>> GetEligibleClientsAsync(string? identification);

    /// <summary>Valida que se haya elegido un cliente existente, activo y sin préstamo activo.</summary>
    Task<OperationResultDto<UserDto>> ValidateClientForAssignmentAsync(string? clientId);

    /// <summary>Valida el formulario completo y evalúa el riesgo del cliente. No crea nada.</summary>
    Task<OperationResultDto<LoanRiskDto>> EvaluateAssignmentAsync(AssignLoanDto dto);

    /// <summary>Valida, crea el préstamo y su tabla, desembolsa y notifica por correo (si el correo falla, el préstamo se mantiene).</summary>
    Task<OperationResultDto> AssignAsync(AssignLoanDto dto, string adminId);

    Task<OperationResultDto<LoanDetailDto>> GetDetailAsync(int id);
    Task<OperationResultDto<LoanListItemDto>> GetForRateEditAsync(int id);
    Task<OperationResultDto> UpdateRateAsync(int id, decimal? newRate);
}
