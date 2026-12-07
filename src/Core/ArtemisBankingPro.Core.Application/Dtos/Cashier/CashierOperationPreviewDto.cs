namespace ArtemisBankingPro.Core.Application.Dtos.Cashier;

/// <summary>Datos de la pantalla de confirmación de un depósito o retiro.</summary>
public class CashierOperationPreviewDto
{
    public string HolderName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
