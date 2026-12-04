namespace ArtemisBankingPro.Core.Domain.Enums;

/// <summary>
/// Operación que originó el movimiento. Permite calcular los indicadores
/// (depósitos, retiros y pagos del día por cajero, transacciones del día, etc.).
/// </summary>
public enum TransactionOperation
{
    InitialBalance,          // Monto inicial al crear cliente o cuenta secundaria
    AdminAdjustment,         // Monto adicional aplicado por el administrador
    LoanDisbursement,        // Desembolso de préstamo
    Deposit,                 // Depósito (cajero)
    Withdrawal,              // Retiro (cajero)
    CreditCardPayment,       // Pago a tarjeta de crédito
    LoanPayment,             // Pago a préstamo
    ThirdPartyTransfer,      // Transacción a cuenta de terceros (cajero)
    ExpressTransfer,         // Transacción express (cliente)
    BeneficiaryTransfer,     // Transacción a beneficiario (cliente)
    OwnAccountsTransfer,     // Transferencia entre cuentas propias (cliente)
    CashAdvance,             // Avance de efectivo
    AccountCancellation,     // Traspaso de balance al cancelar cuenta secundaria
    CommercePayment          // Pago recibido por Hermes Pay
}
