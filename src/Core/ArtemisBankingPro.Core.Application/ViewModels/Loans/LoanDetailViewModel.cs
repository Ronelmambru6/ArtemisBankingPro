namespace ArtemisBankingPro.Core.Application.ViewModels.Loans;

public class LoanDetailViewModel
{
    public string Number { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public int TermInMonths { get; set; }
    public string Status { get; set; } = string.Empty;
    public IReadOnlyList<LoanInstallmentViewModel> Installments { get; set; } = [];
}

public class LoanInstallmentViewModel
{
    public int Number { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Amount { get; set; }
    public decimal PendingBalance { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsLate { get; set; }
}
