using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.Loans;

// ---------------- Datos internos (repositorio) ----------------

public class ApiLoanSummaryDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int TotalInstallments { get; set; }
    public int PaidInstallments { get; set; }
    public decimal PendingAmount { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public int TermInMonths { get; set; }
    public LoanStatus Status { get; set; }
    public bool IsLate { get; set; }
    public decimal MonthlyInstallment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ApiLoanInstallmentDto
{
    public int Number { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Amount { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal PrincipalAmount { get; set; }
    public decimal PendingBalance { get; set; }
    public InstallmentStatus Status { get; set; }
    public bool IsLate { get; set; }
}

public class ApiNewLoanDto
{
    public string UserId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int TermInMonths { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public string AdminId { get; set; } = string.Empty;
}

public record ApiCreatedLoanDto(int Id, string Number, decimal MonthlyInstallment, decimal TotalAmountToPay, DateTime CreatedAt);

public enum ApiRateChangeStatus { Ok, NotFound, NotActive, NoFutureInstallments }

public record ApiRateChangeResultDto(ApiRateChangeStatus Status, string? LoanNumber = null, string? UserId = null,
    decimal? NextInstallmentAmount = null, DateTime? NextDueDate = null);

// ---------------- Respuestas de la API (JSON del documento) ----------------

public class LoanListItemResponse
{
    public string Id { get; set; } = string.Empty;
    public string LoanNumber { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientFullName { get; set; } = string.Empty;
    public decimal CapitalAmount { get; set; }
    public int TotalInstallments { get; set; }
    public int PaidInstallments { get; set; }
    public decimal PendingAmount { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public int TermInMonths { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ClientPaymentStatus { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreatedLoanResponse
{
    public string Id { get; set; } = string.Empty;
    public string LoanNumber { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientFullName { get; set; } = string.Empty;
    public decimal CapitalAmount { get; set; }
    public int TermInMonths { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public decimal MonthlyInstallment { get; set; }
    public decimal TotalAmountToPay { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AmortizationRowResponse
{
    public int InstallmentNumber { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal InstallmentAmount { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal CapitalAmount { get; set; }
    public decimal PendingInstallmentAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public bool IsLate { get; set; }
}

public class LoanDetailResponse
{
    public string Id { get; set; } = string.Empty;
    public string LoanNumber { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientFullName { get; set; } = string.Empty;
    public decimal CapitalAmount { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public int TermInMonths { get; set; }
    public decimal MonthlyInstallment { get; set; }
    public decimal PendingAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ClientPaymentStatus { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public IReadOnlyList<AmortizationRowResponse> Amortization { get; set; } = [];
}

/// <summary>Cuerpo del 409 de alto riesgo.</summary>
public class HighRiskResponse
{
    public string Message { get; set; } = string.Empty;
    public string RiskType { get; set; } = string.Empty;
    public decimal CurrentDebt { get; set; }
    public decimal ProjectedDebt { get; set; }
    public decimal AverageDebt { get; set; }
}

// ---------------- Cuerpos de las solicitudes ----------------

public class CreateLoanRequest
{
    public string? ClientId { get; set; }
    public decimal? CapitalAmount { get; set; }
    public int? TermInMonths { get; set; }
    public decimal? AnnualInterestRate { get; set; }
    public bool? ConfirmHighRisk { get; set; }
}

public class UpdateLoanRateRequest
{
    public decimal? AnnualInterestRate { get; set; }
}
