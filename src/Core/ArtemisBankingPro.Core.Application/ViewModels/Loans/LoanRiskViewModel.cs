namespace ArtemisBankingPro.Core.Application.ViewModels.Loans;

/// <summary>Pantalla de advertencia de alto riesgo. Conserva los datos para confirmar la asignación.</summary>
public class LoanRiskViewModel
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public string ClientIdentification { get; set; } = string.Empty;
    public int TermInMonths { get; set; }
    public decimal Amount { get; set; }
    public decimal AnnualInterestRate { get; set; }

    public string Message { get; set; } = string.Empty;
    public decimal AverageDebt { get; set; }
    public decimal CurrentDebt { get; set; }
    public decimal ProjectedDebt { get; set; }
}
