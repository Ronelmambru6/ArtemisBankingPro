using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Loans;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

/// <summary>Préstamos para la API (#25). La Gestión de préstamos de la Web App (#13) puede reutilizarlo.</summary>
public interface IApiLoanRepository
{
    /// <param name="status">null = todos (activos primero).</param>
    Task<PagedResultDto<ApiLoanSummaryDto>> GetPagedAsync(string? userId, LoanStatus? status, int page, int pageSize, DateTime today);
    Task<ApiLoanSummaryDto?> GetSummaryAsync(int id, DateTime today);
    Task<IReadOnlyList<ApiLoanInstallmentDto>> GetInstallmentsAsync(int loanId, DateTime today);

    Task<bool> HasActiveLoanAsync(string userId);
    Task<bool> HasActivePrincipalAccountAsync(string userId);

    /// <summary>Crea el préstamo, su tabla de amortización y el desembolso (CRÉDITO) en una sola operación.</summary>
    Task<ApiCreatedLoanDto> CreateAsync(ApiNewLoanDto loan);

    /// <summary>Cambia la tasa y recalcula solo las cuotas futuras pendientes.</summary>
    Task<ApiRateChangeResultDto> UpdateRateAsync(int id, decimal annualRate, DateTime today);
}
