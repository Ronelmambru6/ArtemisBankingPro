namespace ArtemisBankingPro.Core.Application.Dtos.Loan;

public class LoanSearchDto
{
    public string? Identification { get; set; }

    /// <summary>null (por defecto), "Activos", "Completados" o "Todos".</summary>
    public string? Status { get; set; }
}
