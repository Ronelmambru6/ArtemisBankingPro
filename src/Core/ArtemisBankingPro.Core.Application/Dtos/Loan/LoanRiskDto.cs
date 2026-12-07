namespace ArtemisBankingPro.Core.Application.Dtos.Loan;

public enum LoanRiskLevel
{
    /// <summary>Sin advertencia: el préstamo se crea directamente.</summary>
    None,

    /// <summary>La deuda actual del cliente ya supera el promedio del sistema.</summary>
    AlreadyHighRisk,

    /// <summary>La deuda proyectada con el nuevo préstamo superaría el promedio.</summary>
    WillBecomeHighRisk
}

public class LoanRiskDto
{
    public LoanRiskLevel Level { get; set; }
    public string? Message { get; set; }
    public decimal AverageDebt { get; set; }
    public decimal CurrentDebt { get; set; }
    public decimal ProjectedDebt { get; set; }
}
