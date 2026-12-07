using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class TransactionRepository(ApplicationContext context)
    : GenericRepository<Transaction>(context), ITransactionRepository
{
    public Task<List<Transaction>> GetByAccountAsync(int savingsAccountId) =>
        Set.AsNoTracking()
            .Where(t => t.SavingsAccountId == savingsAccountId)
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .ToListAsync();

    public Task<List<Transaction>> GetByDateAsync(DateTime date)
    {
        var start = date.Date;
        var end = start.AddDays(1);
        return Set.AsNoTracking().Where(t => t.CreatedAt >= start && t.CreatedAt < end).ToListAsync();
    }
}
