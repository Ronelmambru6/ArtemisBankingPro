using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.Cashier;

public class CashierHomeViewModel
{
    public int TransactionsToday { get; set; }
    public int PaymentsToday { get; set; }
    public int DepositsToday { get; set; }
    public int WithdrawalsToday { get; set; }
}

public class DepositViewModel
{
    [Required(ErrorMessage = "El número de cuenta destino es requerido.")]
    [Display(Name = "Número de cuenta destino")]
    public string? AccountNumber { get; set; }

    [Required(ErrorMessage = "El monto a depositar es requerido.")]
    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El monto a depositar debe ser mayor que cero.")]
    [Display(Name = "Monto a depositar")]
    public decimal? Amount { get; set; }
}

public class WithdrawalViewModel
{
    [Required(ErrorMessage = "El número de cuenta origen es requerido.")]
    [Display(Name = "Número de cuenta origen")]
    public string? AccountNumber { get; set; }

    [Required(ErrorMessage = "El monto a retirar es requerido.")]
    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El monto a retirar debe ser mayor que cero.")]
    [Display(Name = "Monto a retirar")]
    public decimal? Amount { get; set; }
}

/// <summary>Pantalla de confirmación de un depósito o retiro. Conserva los datos para ejecutar la operación.</summary>
public class CashierOperationConfirmationViewModel
{
    public string HolderName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
