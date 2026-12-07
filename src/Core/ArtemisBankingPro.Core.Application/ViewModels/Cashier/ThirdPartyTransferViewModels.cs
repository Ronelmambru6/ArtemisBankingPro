using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.Cashier;

public class ThirdPartyTransferViewModel
{
    [Required(ErrorMessage = "El número de cuenta origen es requerido.")]
    [Display(Name = "Número de cuenta origen")]
    public string? OriginAccountNumber { get; set; }

    [Required(ErrorMessage = "El número de cuenta destino es requerido.")]
    [Display(Name = "Número de cuenta destino")]
    public string? DestinationAccountNumber { get; set; }

    [Required(ErrorMessage = "El monto de la transacción es requerido.")]
    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El monto de la transacción debe ser mayor que cero.")]
    [Display(Name = "Monto de la transacción")]
    public decimal? Amount { get; set; }
}

/// <summary>Pantalla de confirmación de la transacción. Conserva los datos para ejecutarla.</summary>
public class ThirdPartyTransferConfirmationViewModel
{
    public string OriginHolderName { get; set; } = string.Empty;
    public string OriginAccountNumber { get; set; } = string.Empty;
    public string DestinationHolderName { get; set; } = string.Empty;
    public string DestinationAccountNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
