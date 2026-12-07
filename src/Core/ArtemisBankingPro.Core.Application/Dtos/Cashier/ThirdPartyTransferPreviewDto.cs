namespace ArtemisBankingPro.Core.Application.Dtos.Cashier;

/// <summary>Datos de la pantalla de confirmación de una transacción a cuenta de terceros.</summary>
public class ThirdPartyTransferPreviewDto
{
    public string OriginHolderName { get; set; } = string.Empty;
    public string OriginAccountNumber { get; set; } = string.Empty;
    public string DestinationHolderName { get; set; } = string.Empty;
    public string DestinationAccountNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
