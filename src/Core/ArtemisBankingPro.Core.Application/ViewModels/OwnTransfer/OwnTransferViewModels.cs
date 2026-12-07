using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.OwnTransfer;

public class OwnTransferAccountOptionViewModel
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
}

public class OwnTransferViewModel
{
    [Required(ErrorMessage = "La cuenta de origen es requerida.")]
    [Display(Name = "Cuenta de origen")]
    public int? OriginAccountId { get; set; }

    [Required(ErrorMessage = "La cuenta de destino es requerida.")]
    [Display(Name = "Cuenta de destino")]
    public int? DestinationAccountId { get; set; }

    [Required(ErrorMessage = "El monto a transferir es requerido.")]
    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El monto a transferir debe ser mayor que cero.")]
    [Display(Name = "Monto a transferir")]
    public decimal? Amount { get; set; }

    public List<OwnTransferAccountOptionViewModel> Accounts { get; set; } = [];
}

/// <summary>Pantalla de confirmación. Conserva los datos para ejecutar la transferencia.</summary>
public class OwnTransferConfirmationViewModel
{
    public int OriginAccountId { get; set; }
    public string OriginAccountNumber { get; set; } = string.Empty;
    public int DestinationAccountId { get; set; }
    public string DestinationAccountNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
