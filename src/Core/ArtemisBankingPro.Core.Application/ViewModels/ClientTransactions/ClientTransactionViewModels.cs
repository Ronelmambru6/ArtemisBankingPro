using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.ClientTransactions;

public class OptionViewModel
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
}

public class ExpressTransferViewModel
{
    [Required(ErrorMessage = "El número de cuenta destino es requerido.")]
    [Display(Name = "Número de cuenta destino")]
    public string DestinationAccountNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "El monto a transferir es requerido.")]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335",
        ErrorMessage = "El monto a transferir debe ser mayor que cero.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Monto a transferir")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "La cuenta de origen es requerida.")]
    [Display(Name = "Cuenta de origen")]
    public int? SourceAccountId { get; set; }

    public IReadOnlyList<OptionViewModel> Accounts { get; set; } = [];
}

public class BeneficiaryTransferViewModel
{
    [Required(ErrorMessage = "El beneficiario es requerido.")]
    [Display(Name = "Beneficiario")]
    public int? BeneficiaryId { get; set; }

    [Required(ErrorMessage = "El monto a transferir es requerido.")]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335",
        ErrorMessage = "El monto a transferir debe ser mayor que cero.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Monto a transferir")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "La cuenta de origen es requerida.")]
    [Display(Name = "Cuenta de origen")]
    public int? SourceAccountId { get; set; }

    public IReadOnlyList<OptionViewModel> Beneficiaries { get; set; } = [];
    public IReadOnlyList<OptionViewModel> Accounts { get; set; } = [];
}

public class ClientCardPaymentViewModel
{
    [Required(ErrorMessage = "La tarjeta de crédito destino es requerida.")]
    [Display(Name = "Tarjeta de crédito destino")]
    public int? CreditCardId { get; set; }

    [Required(ErrorMessage = "La cuenta de origen es requerida.")]
    [Display(Name = "Cuenta de origen")]
    public int? SourceAccountId { get; set; }

    [Required(ErrorMessage = "El monto a pagar es requerido.")]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335",
        ErrorMessage = "El monto a pagar debe ser mayor que cero.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Monto a pagar")]
    public decimal? Amount { get; set; }

    public IReadOnlyList<OptionViewModel> CreditCards { get; set; } = [];
    public IReadOnlyList<OptionViewModel> Accounts { get; set; } = [];
}

public class ClientLoanPaymentViewModel
{
    [Required(ErrorMessage = "El préstamo a pagar es requerido.")]
    [Display(Name = "Préstamo a pagar")]
    public int? LoanId { get; set; }

    [Required(ErrorMessage = "La cuenta de origen es requerida.")]
    [Display(Name = "Cuenta de origen")]
    public int? SourceAccountId { get; set; }

    [Required(ErrorMessage = "El monto a pagar es requerido.")]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335",
        ErrorMessage = "El monto a pagar debe ser mayor que cero.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Monto a pagar")]
    public decimal? Amount { get; set; }

    public IReadOnlyList<OptionViewModel> Loans { get; set; } = [];
    public IReadOnlyList<OptionViewModel> Accounts { get; set; } = [];
}

public class TransferConfirmationViewModel
{
    public string Title { get; set; } = string.Empty;
    public string DestinationHolder { get; set; } = string.Empty;
    public string DestinationAccountNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    /// <summary>Acción POST que ejecuta la transferencia (ExpressConfirm o BeneficiaryConfirm).</summary>
    public string ConfirmAction { get; set; } = string.Empty;
}
