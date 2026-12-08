namespace ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;

public class SavingsAccountSearchDto
{
    public string? Identification { get; set; }

    /// <summary>null (por defecto), "Activas", "Canceladas" o "Todas".</summary>
    public string? Status { get; set; }

    /// <summary>null/"Todas", "Principal" o "Secundaria".</summary>
    public string? Type { get; set; }
}
