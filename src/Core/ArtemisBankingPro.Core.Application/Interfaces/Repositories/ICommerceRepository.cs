using ArtemisBankingPro.Core.Domain.Entities;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface ICommerceRepository : IGenericRepository<Commerce>
{
    Task<Commerce?> GetByUserIdAsync(string userId);
    Task<bool> RncExistsAsync(string rnc, int? excludeId = null);
    Task<bool> EmailExistsAsync(string email, int? excludeId = null);
}
