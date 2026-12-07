using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.CreditCards;

public class EditCreditCardViewModel
{
    public int Id { get; set; }
    public string MaskedNumber { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public decimal CurrentDebt { get; set; }

    [Required(ErrorMessage = "El límite de la tarjeta es requerido.")]
    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El límite de la tarjeta debe ser mayor que cero.")]
    [Display(Name = "Límite de la tarjeta")]
    public decimal? CreditLimit { get; set; }
}
