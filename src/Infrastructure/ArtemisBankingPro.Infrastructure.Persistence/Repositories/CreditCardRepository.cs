using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class CreditCardRepository(ApplicationContext context)
    : GenericRepository<CreditCard>(context), ICreditCardRepository
{
    public Task<CreditCard?> GetByNumberAsync(string number) =>
        Set.FirstOrDefaultAsync(c => c.Number == number);

    public Task<CreditCard?> GetWithConsumptionsAsync(int id) =>
        Set.Include(c => c.Consumptions.OrderByDescending(x => x.CreatedAt))
            .ThenInclude(x => x.Commerce)
            .FirstOrDefaultAsync(c => c.Id == id);

    public Task<List<CreditCard>> GetByUserAsync(string userId) =>
        Set.AsNoTracking().Where(c => c.UserId == userId).OrderByDescending(c => c.CreatedAt).ToListAsync();

    public Task<bool> NumberExistsAsync(string number) => Set.AnyAsync(c => c.Number == number);
}
