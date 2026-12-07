using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

/// <summary>Consultas y operaciones de la gestión de tarjetas de crédito del administrador.</summary>
public interface ICreditCardManagementRepository
{
    /// <param name="status">null = activas y canceladas.</param>
    /// <param name="activeFirst">Activas primero y luego canceladas; en cada grupo, de la más reciente a la más antigua.</param>
    Task<PagedResultDto<CreditCardListItemDto>> GetPagedAsync(
        string? userId, CreditCardStatus? status, bool activeFirst, int page, int pageSize);

    Task<bool> UserHasCardsAsync(string userId);
    Task<CreditCardListItemDto?> GetByIdAsync(int id);

    /// <summary>Consumos de la tarjeta, del más reciente al más antiguo.</summary>
    Task<IReadOnlyList<CardConsumptionRowDto>> GetConsumptionsAsync(int cardId);

    /// <summary>
    /// Crea la tarjeta activa con deuda 0, número único de 16 dígitos, vencimiento a 3 años y CVC de 3 dígitos
    /// guardado solo como hash SHA-256.
    /// </summary>
    Task<CreditCardCreatedDto> CreateAsync(NewCreditCardDto card);

    Task UpdateLimitAsync(int id, decimal newLimit);

    /// <summary>Cambia el estado a cancelada. No elimina la tarjeta ni sus consumos.</summary>
    Task CancelAsync(int id);
}
