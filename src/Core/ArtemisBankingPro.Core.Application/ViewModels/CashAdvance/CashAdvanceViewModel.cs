using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.CashAdvance;

public class CashAdvanceOptionViewModel
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
}

public class CashAdvanceViewModel
{
    [Required(ErrorMessage = "La tarjeta de crédito origen es requerida.")]
    [Display(Name = "Tarjeta de crédito origen")]
    public int? CreditCardId { get; set; }

    [Required(ErrorMessage = "La cuenta de ahorro destino es requerida.")]
    [Display(Name = "Cuenta de ahorro destino")]
    public int? SavingsAccountId { get; set; }

    [Required(ErrorMessage = "El monto del avance es requerido.")]
    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El monto del avance debe ser mayor que cero.")]
    [Display(Name = "Monto del avance de efectivo")]
    public decimal? Amount { get; set; }

    public List<CashAdvanceOptionViewModel> Cards { get; set; } = [];
    public List<CashAdvanceOptionViewModel> Accounts { get; set; } = [];
}
