using ArtemisBankingPro.Core.Application.Dtos.Cashier;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public enum WithdrawalOutcome
{
    Approved,
    AccountNotAvailable,
    InsufficientFunds
}

/// <summary>Operaciones del cajero sobre cuentas de ahorro y sus indicadores del día.</summary>
public interface ICashierRepository
{
    /// <summary>
    /// Indicadores del cajero para el día indicado. Cada operación cuenta una sola vez
    /// (las transferencias generan DÉBITO y CRÉDITO: solo se cuenta el DÉBITO) y solo las aprobadas.
    /// </summary>
    Task<CashierIndicatorsDto> GetIndicatorsAsync(string cashierId, DateTime today);

    /// <summary>Cuenta activa con ese número (null si no existe o está cancelada).</summary>
    Task<SavingsAccountDto?> GetActiveAccountByNumberAsync(string number);

    /// <summary>Suma al balance y registra el CRÉDITO (origen DEPÓSITO). False si la cuenta ya no está activa.</summary>
    Task<bool> DepositAsync(int accountId, decimal amount, string cashierId, DateTime now);

    /// <summary>
    /// Resta del balance y registra el DÉBITO (beneficiario RETIRO). Si no hay fondos suficientes registra
    /// el intento como RECHAZADO sin modificar el balance.
    /// </summary>
    Task<WithdrawalOutcome> WithdrawAsync(int accountId, decimal amount, string cashierId, DateTime now);

    /// <summary>Registra un retiro RECHAZADO por fondos insuficientes sin afectar el balance.</summary>
    Task RegisterRejectedWithdrawalAsync(int accountId, decimal amount, string cashierId, DateTime now);
}
