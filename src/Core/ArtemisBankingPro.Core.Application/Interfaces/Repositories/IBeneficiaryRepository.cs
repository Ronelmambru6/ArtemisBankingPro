using ArtemisBankingPro.Core.Domain.Entities;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface IBeneficiaryRepository : IGenericRepository<Beneficiary>
{
    /// <summary>Beneficiarios del cliente, con su cuenta incluida.</summary>
    Task<List<Beneficiary>> GetByUserAsync(string userId);

    Task<bool> ExistsAsync(string userId, int savingsAccountId);
}
