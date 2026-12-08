using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Loans;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

/// <summary>Préstamos para la API (#25). La Gestión de préstamos de la Web App (#13) puede reutilizarlo.</summary>
public interface ILoanManagementRepository
{
    /// <param name="status">null = todos (activos primero).</param>
    Task<PagedResultDto<LoanSummaryDto>> GetPagedAsync(string? userId, LoanStatus? status, int page, int pageSize, DateTime today);
    Task<LoanSummaryDto?> GetSummaryAsync(int id, DateTime today);
    Task<IReadOnlyList<LoanInstallmentDetailDto>> GetInstallmentsAsync(int loanId, DateTime today);

    Task<bool> HasActiveLoanAsync(string userId);
    Task<bool> HasActivePrincipalAccountAsync(string userId);

    /// <summary>Crea el préstamo, su tabla de amortización y el desembolso (CRÉDITO) en una sola operación.</summary>
    Task<CreatedLoanDto> CreateAsync(NewLoanDto loan);

    /// <summary>Cambia la tasa y recalcula solo las cuotas futuras pendientes.</summary>
    Task<RateChangeResultDto> UpdateRateAsync(int id, decimal annualRate, DateTime today);
}
