using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class CommerceRepository(ApplicationContext context)
    : GenericRepository<Commerce>(context), ICommerceRepository
{
    public Task<Commerce?> GetByUserIdAsync(string userId) =>
        Set.FirstOrDefaultAsync(c => c.UserId == userId);

    public Task<bool> RncExistsAsync(string rnc, int? excludeId = null) =>
        Set.AnyAsync(c => c.Rnc == rnc && (excludeId == null || c.Id != excludeId));

    public Task<bool> EmailExistsAsync(string email, int? excludeId = null) =>
        Set.AnyAsync(c => c.Email == email && (excludeId == null || c.Id != excludeId));
}
