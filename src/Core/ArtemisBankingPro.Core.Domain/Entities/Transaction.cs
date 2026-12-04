using ArtemisBankingPro.Core.Domain.Common;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Domain.Entities;

/// <summary>
/// Movimiento en el historial de una cuenta de ahorro.
/// Una transferencia genera dos registros: DÉBITO en la cuenta origen y CRÉDITO en la destino.
/// </summary>
public class Transaction : BaseEntity
{
    /// <summary>Cuenta en cuyo historial aparece el movimiento.</summary>
    public int SavingsAccountId { get; set; }
    public SavingsAccount SavingsAccount { get; set; } = null!;

    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; }
    public TransactionOperation Operation { get; set; }

    /// <summary>Texto mostrado como origen: n° de cuenta, "DEPÓSITO", últimos 4 de la tarjeta, n° de préstamo...</summary>
    public string Origin { get; set; } = string.Empty;

    /// <summary>Texto mostrado como beneficiario: n° de cuenta, "RETIRO", últimos 4 de la tarjeta, n° de préstamo...</summary>
    public string Beneficiary { get; set; } = string.Empty;

    /// <summary>Usuario que ejecutó la operación (cajero, cliente, administrador o comercio).</summary>
    public string? ResponsibleUserId { get; set; }

    /// <summary>Referencias internas para trazabilidad.</summary>
    public int? CreditCardId { get; set; }
    public CreditCard? CreditCard { get; set; }
    public int? LoanId { get; set; }
    public Loan? Loan { get; set; }
}
