using ArtemisBankingPro.Core.Application.Dtos.OwnTransfer;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface IOwnTransferRepository
{
    /// <summary>Cuentas de ahorro activas del cliente (principal primero, luego por balance descendente).</summary>
    Task<IReadOnlyList<OwnTransferAccountDto>> GetActiveAccountsAsync(string userId);

    Task<OwnTransferAccountDto?> GetAccountAsync(int accountId);

    /// <summary>
    /// Resta del origen y suma al destino de forma atómica, registrando el DÉBITO y el CRÉDITO.
    /// Si el origen no tiene fondos registra el intento como RECHAZADO sin modificar balances.
    /// </summary>
    Task<OwnTransferOutcome> TransferAsync(int originId, int destinationId, decimal amount, string userId, DateTime now);

    /// <summary>Registra un intento RECHAZADO (DÉBITO) en la cuenta origen sin afectar balances.</summary>
    Task RegisterRejectedAsync(int originId, string destinationNumber, decimal amount, string userId, DateTime now);
}
