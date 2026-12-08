using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.HermesPay;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface IHermesPayRepository
{
    Task<HermesCommerceDto?> GetCommerceByIdAsync(int commerceId);
    Task<HermesCommerceDto?> GetCommerceByUserIdAsync(string userId);

    /// <summary>Cuenta de ahorro principal ACTIVA del usuario, o null.</summary>
    Task<HermesAccountDto?> GetActivePrincipalAccountAsync(string userId);

    Task<HermesCardDto?> GetCardByNumberAsync(string cardNumber);

    /// <summary>Pagos recibidos (CRÉDITO) en la cuenta principal del usuario, del más reciente al más antiguo.</summary>
    Task<PagedResultDto<HermesTransactionDto>> GetReceivedPaymentsAsync(string commerceUserId, int page, int pageSize);

    /// <summary>
    /// Procesa el pago en una sola operación atómica: si hay crédito, aumenta la deuda, acredita la cuenta,
    /// registra la transacción CRÉDITO y el consumo APROBADO; si no, solo registra el consumo RECHAZADO.
    /// </summary>
    Task<HermesPaymentOutcome> ProcessPaymentAsync(
        int cardId, int commerceId, int accountId, decimal amount, string responsibleUserId, DateTime now);
}
