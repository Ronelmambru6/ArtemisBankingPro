using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Loan;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

/// <summary>Consultas y operaciones de la gestión de préstamos del administrador.</summary>
public interface ILoanManagementRepository
{
    /// <param name="status">null = activos y completados.</param>
    /// <param name="activeFirst">Activos primero y luego completados; en cada grupo, del más reciente al más antiguo.</param>
    /// <param name="today">Fecha actual, para determinar las cuotas vencidas (mora).</param>
    Task<PagedResultDto<LoanListItemDto>> GetPagedAsync(
        string? userId, LoanStatus? status, bool activeFirst, int page, int pageSize, DateTime today);

    Task<bool> UserHasLoansAsync(string userId);
    Task<LoanListItemDto?> GetByIdAsync(int id, DateTime today);
    Task<IReadOnlyList<LoanInstallmentDto>> GetInstallmentsAsync(int loanId);

    /// <summary>Ids (de los indicados) que ya tienen un préstamo activo.</summary>
    Task<IReadOnlySet<string>> GetClientIdsWithActiveLoanAsync(IReadOnlyCollection<string> clientIds);

    Task<bool> HasActiveLoanAsync(string userId);

    /// <summary>
    /// Registra el préstamo con su tabla de amortización y desembolsa el monto en la cuenta principal activa
    /// del cliente (balance + transacción de CRÉDITO), todo en un único guardado. Null si no tiene cuenta principal activa.
    /// </summary>
    Task<LoanCreatedDto?> CreateWithDisbursementAsync(NewLoanDto loan);

    /// <summary>Cuotas pendientes con vencimiento posterior a la fecha indicada, ordenadas por número.</summary>
    Task<IReadOnlyList<LoanInstallmentDto>> GetFuturePendingInstallmentsAsync(int loanId, DateTime today);

    /// <summary>Guarda la nueva tasa del préstamo y los nuevos valores de las cuotas futuras.</summary>
    Task ApplyRateChangeAsync(int loanId, decimal newRate, IReadOnlyList<InstallmentRecalcDto> installments);
}
