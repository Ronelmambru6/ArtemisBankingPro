using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class BeneficiaryRepository(ApplicationContext context)
    : GenericRepository<Beneficiary>(context), IBeneficiaryRepository
{
    public Task<List<Beneficiary>> GetByUserAsync(string userId) =>
        Set.AsNoTracking()
            .Include(b => b.SavingsAccount)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

    public Task<bool> ExistsAsync(string userId, int savingsAccountId) =>
        Set.AnyAsync(b => b.UserId == userId && b.SavingsAccountId == savingsAccountId);
}
