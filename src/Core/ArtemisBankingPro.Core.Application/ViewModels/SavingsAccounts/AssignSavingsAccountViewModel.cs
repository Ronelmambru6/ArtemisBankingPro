using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;

public class AssignSavingsAccountViewModel
{
    [Required(ErrorMessage = "El cliente seleccionado es requerido.")]
    public string ClientId { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;
    public string ClientIdentification { get; set; } = string.Empty;

    [Required(ErrorMessage = "El balance inicial es requerido.")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "El balance inicial no puede ser negativo.")]
    [Display(Name = "Balance inicial")]
    public decimal? InitialBalance { get; set; }
}
