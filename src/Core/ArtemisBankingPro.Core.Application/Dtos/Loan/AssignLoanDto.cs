namespace ArtemisBankingPro.Core.Application.Dtos.Loan;

/// <summary>Datos del formulario de asignación de préstamo.</summary>
public class AssignLoanDto
{
    public string ClientId { get; set; } = string.Empty;
    public int TermInMonths { get; set; }
    public decimal Amount { get; set; }
    public decimal AnnualInterestRate { get; set; }
}
