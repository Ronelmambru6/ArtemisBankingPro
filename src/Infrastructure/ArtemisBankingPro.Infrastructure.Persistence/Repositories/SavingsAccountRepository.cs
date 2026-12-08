using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class SavingsAccountRepository(ApplicationContext context)
    : GenericRepository<SavingsAccount>(context), ISavingsAccountRepository
{
    public Task<SavingsAccount?> GetByNumberAsync(string number) =>
        Set.FirstOrDefaultAsync(a => a.Number == number);

    public Task<List<SavingsAccount>> GetByUserAsync(string userId) =>
        Set.AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.Type) // Principal primero
            .ThenBy(a => a.CreatedAt)
            .ToListAsync();

    public Task<SavingsAccount?> GetActivePrincipalAsync(string userId) =>
        Set.FirstOrDefaultAsync(a => a.UserId == userId
                                     && a.Type == AccountType.Principal
                                     && a.Status == SavingsAccountStatus.Active);

    public Task<bool> NumberExistsAsync(string number) => Set.AnyAsync(a => a.Number == number);
}
