using ArtemisBankingPro.Core.Application.Helpers;

namespace ArtemisBankingPro.Core.Application.Dtos.Loan;

/// <summary>Datos ya validados y calculados para registrar el préstamo.</summary>
public class NewLoanDto
{
    public string ClientId { get; set; } = string.Empty;
    public string AdminId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int TermInMonths { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public DateTime CreatedAt { get; set; }
    public IReadOnlyList<LoanScheduleRow> Schedule { get; set; } = [];
}

public class LoanCreatedDto
{
    public string Number { get; set; } = string.Empty;
    public decimal MonthlyPayment { get; set; }
}

/// <summary>Nuevos valores de una cuota futura tras cambiar la tasa.</summary>
public class InstallmentRecalcDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal PrincipalAmount { get; set; }
}
