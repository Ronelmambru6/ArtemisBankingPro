namespace ArtemisBankingPro.Core.Application.Dtos.ClientProducts;

public class ClientLoanDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int TotalInstallments { get; set; }
    public int PaidInstallments { get; set; }
    public decimal PendingAmount { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public int TermInMonths { get; set; }

    /// <summary>En mora: al menos una cuota vencida que no está pagada completamente.</summary>
    public bool IsLate { get; set; }
}
