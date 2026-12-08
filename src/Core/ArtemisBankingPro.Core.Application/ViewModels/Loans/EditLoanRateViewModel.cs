using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.Loans;

public class EditLoanRateViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "La tasa de interés anual es requerida.")]
    [AnnualRate]
    [Display(Name = "Tasa de interés anual")]
    public decimal? AnnualInterestRate { get; set; }
}
