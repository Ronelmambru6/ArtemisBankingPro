using ArtemisBankingPro.Core.Domain.Entities;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface ICreditCardRepository : IGenericRepository<CreditCard>
{
    Task<CreditCard?> GetByNumberAsync(string number);

    /// <summary>Tarjeta con sus consumos (más recientes primero).</summary>
    Task<CreditCard?> GetWithConsumptionsAsync(int id);

    Task<List<CreditCard>> GetByUserAsync(string userId);

    /// <summary>Indica si el número de 16 dígitos ya existe.</summary>
    Task<bool> NumberExistsAsync(string number);
}
