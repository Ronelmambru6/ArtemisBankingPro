namespace ArtemisBankingPro.Core.Application.Dtos.CreditCard;

public class CreditCardSearchDto
{
    public string? Identification { get; set; }

    /// <summary>null (por defecto), "Activas", "Canceladas" o "Todas".</summary>
    public string? Status { get; set; }
}
