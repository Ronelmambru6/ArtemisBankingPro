using ArtemisBankingPro.Core.Domain.Entities;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface ISavingsAccountRepository : IGenericRepository<SavingsAccount>
{
    Task<SavingsAccount?> GetByNumberAsync(string number);
    Task<List<SavingsAccount>> GetByUserAsync(string userId);

    /// <summary>Cuenta principal activa del usuario (null si no tiene).</summary>
    Task<SavingsAccount?> GetActivePrincipalAsync(string userId);

    /// <summary>Indica si el número ya existe como cuenta de ahorro.</summary>
    Task<bool> NumberExistsAsync(string number);
}
