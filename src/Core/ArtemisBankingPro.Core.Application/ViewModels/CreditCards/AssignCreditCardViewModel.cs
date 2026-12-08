using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.CreditCards;

public class AssignCreditCardViewModel
{
    [Required(ErrorMessage = "El cliente seleccionado es requerido.")]
    public string ClientId { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;
    public string ClientIdentification { get; set; } = string.Empty;

    [Required(ErrorMessage = "El límite de crédito es requerido.")]
    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El límite de crédito debe ser mayor que cero.")]
    [Display(Name = "Límite de crédito")]
    public decimal? CreditLimit { get; set; }
}
