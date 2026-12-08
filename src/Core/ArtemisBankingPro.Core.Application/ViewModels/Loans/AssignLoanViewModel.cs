using System.ComponentModel.DataAnnotations;
using ArtemisBankingPro.Core.Application.Helpers;

namespace ArtemisBankingPro.Core.Application.ViewModels.Loans;

public class AssignLoanViewModel
{
    [Required(ErrorMessage = "El cliente seleccionado es requerido.")]
    public string ClientId { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;
    public string ClientIdentification { get; set; } = string.Empty;

    [Required(ErrorMessage = "El plazo del préstamo es requerido.")]
    [LoanTerm]
    [Display(Name = "Plazo del préstamo")]
    public int? TermInMonths { get; set; }

    [Required(ErrorMessage = "El monto a prestar es requerido.")]
    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El monto a prestar debe ser mayor que cero.")]
    [Display(Name = "Monto a prestar")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "La tasa de interés anual es requerida.")]
    [AnnualRate]
    [Display(Name = "Tasa de interés anual")]
    public decimal? AnnualInterestRate { get; set; }

    public IReadOnlyList<int> TermOptions => LoanCalculator.AllowedTerms;
}
