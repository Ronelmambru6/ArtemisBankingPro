namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public enum ThirdPartyTransferOutcome
{
    Approved,
    AccountNotAvailable,
    InsufficientFunds
}

/// <summary>Transacciones entre cuentas de ahorro de terceros realizadas por un cajero.</summary>
public interface IThirdPartyTransferRepository
{
    /// <summary>
    /// Resta del origen y suma al destino de forma atómica, registrando el DÉBITO y el CRÉDITO.
    /// Si el origen no tiene fondos registra el intento como RECHAZADO sin modificar balances.
    /// </summary>
    Task<ThirdPartyTransferOutcome> TransferAsync(int originId, int destinationId, decimal amount, string cashierId, DateTime now);

    /// <summary>Registra un intento RECHAZADO (DÉBITO) en la cuenta origen sin afectar balances.</summary>
    Task RegisterRejectedAsync(int originId, string destinationNumber, decimal amount, string cashierId, DateTime now);
}
