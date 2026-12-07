using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.Loan;

public class LoanInstallmentDto
{
    public int Id { get; set; }
    public int Number { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Amount { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal PrincipalAmount { get; set; }
    public decimal PendingBalance { get; set; }
    public InstallmentStatus Status { get; set; }
    public bool IsLate { get; set; }
}
