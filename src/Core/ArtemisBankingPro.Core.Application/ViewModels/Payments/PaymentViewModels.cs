using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.Payments;

public class CardPaymentViewModel
{
    [Required(ErrorMessage = "El número de cuenta origen es requerido.")]
    [Display(Name = "Número de cuenta origen")]
    public string SourceAccountNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "El número de tarjeta de crédito es requerido.")]
    [RegularExpression(@"^\d{16}$", ErrorMessage = "El número de tarjeta debe contener 16 dígitos.")]
    [Display(Name = "Número de tarjeta de crédito")]
    public string CardNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "El monto a pagar es requerido.")]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "El monto a pagar debe ser mayor que cero.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Monto a pagar")]
    public decimal? Amount { get; set; }
}

public class LoanPaymentViewModel
{
    [Required(ErrorMessage = "El número de cuenta origen es requerido.")]
    [Display(Name = "Número de cuenta origen")]
    public string SourceAccountNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "El número del préstamo es requerido.")]
    [RegularExpression(@"^\d{9}$", ErrorMessage = "El número del préstamo debe contener 9 dígitos.")]
    [Display(Name = "Número del préstamo")]
    public string LoanNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "El monto a pagar es requerido.")]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "El monto a pagar debe ser mayor que cero.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Monto a pagar")]
    public decimal? Amount { get; set; }
}

public class PaymentConfirmationViewModel
{
    public string Title { get; set; } = string.Empty;
    public string SourceAccountHolder { get; set; } = string.Empty;
    public string SourceAccountNumber { get; set; } = string.Empty;
    public string TargetHolderCaption { get; set; } = string.Empty;
    public string TargetHolder { get; set; } = string.Empty;
    public string TargetCaption { get; set; } = string.Empty;
    public string TargetLabel { get; set; } = string.Empty;
    public decimal EnteredAmount { get; set; }
    public decimal EffectiveAmount { get; set; }
}
