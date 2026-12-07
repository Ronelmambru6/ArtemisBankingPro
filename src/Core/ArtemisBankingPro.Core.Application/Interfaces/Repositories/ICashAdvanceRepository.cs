using ArtemisBankingPro.Core.Application.Dtos.CashAdvance;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface ICashAdvanceRepository
{
    /// <summary>Tarjetas activas del cliente.</summary>
    Task<IReadOnlyList<CashAdvanceCardDto>> GetActiveCardsAsync(string userId);

    /// <summary>Cuentas de ahorro activas del cliente.</summary>
    Task<IReadOnlyList<CashAdvanceAccountDto>> GetActiveAccountsAsync(string userId);

    Task<CashAdvanceCardDto?> GetCardAsync(int cardId);
    Task<CashAdvanceAccountDto?> GetAccountAsync(int accountId);

    /// <summary>
    /// Procesa el avance de forma atómica: acredita <paramref name="amount"/> en la cuenta, suma <paramref name="total"/>
    /// (monto + interés) a la deuda de la tarjeta y registra el CRÉDITO y el consumo AVANCE. Si el total supera el crédito
    /// disponible registra el consumo como RECHAZADO sin tocar balance ni deuda.
    /// </summary>
    Task<CashAdvanceOutcome> ProcessAsync(int cardId, int accountId, decimal amount, decimal total, string userId, DateTime now);
}
