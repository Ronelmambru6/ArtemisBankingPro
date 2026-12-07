using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.Beneficiaries;

public class BeneficiaryListItemViewModel
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
}

public class AddBeneficiaryViewModel
{
    [Required(ErrorMessage = "El número de cuenta es requerido.")]
    [RegularExpression(@"^\d{9}$", ErrorMessage = "El número de cuenta debe contener exactamente 9 dígitos.")]
    [Display(Name = "Número de cuenta")]
    public string? AccountNumber { get; set; }
}
