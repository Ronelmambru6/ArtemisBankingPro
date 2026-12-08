using ArtemisBankingPro.Core.Application.Dtos.Loans;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Features.Loans;

internal static class ApiLoanFeatureHelpers
{
    public static readonly int[] AllowedTerms = [6, 12, 18, 24, 30, 36, 42, 48, 54, 60];

    public static string StatusLabel(LoanStatus status) => status == LoanStatus.Active ? "Activo" : "Completado";
    public static string PaymentStatusLabel(bool isLate) => isLate ? "En mora" : "Al día";

    public static LoanListItemResponse ToListItem(ApiLoanSummaryDto l, string clientName) => new()
    {
        Id = l.Id.ToString(),
        LoanNumber = l.Number,
        ClientId = l.UserId,
        ClientFullName = clientName,
        CapitalAmount = l.Amount,
        TotalInstallments = l.TotalInstallments,
        PaidInstallments = l.PaidInstallments,
        PendingAmount = l.PendingAmount,
        AnnualInterestRate = l.AnnualInterestRate,
        TermInMonths = l.TermInMonths,
        Status = StatusLabel(l.Status),
        ClientPaymentStatus = PaymentStatusLabel(l.IsLate),
        CreatedAt = l.CreatedAt
    };
}
