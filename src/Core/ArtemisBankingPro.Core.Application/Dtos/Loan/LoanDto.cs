using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.Loan;

public class LoanDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int TermInMonths { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public LoanStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Tabla de amortización. Vacía si el préstamo se consultó sin cuotas.</summary>
    public List<LoanInstallmentDto> Installments { get; set; } = [];
}
