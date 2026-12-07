using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class UnitOfWork(ApplicationContext context) : IUnitOfWork
{
    public async Task ExecuteInTransactionAsync(Func<Task> operation) =>
        await ExecuteInTransactionAsync(async () =>
        {
            await operation();
            return true;
        });

    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation)
    {
        // Si ya hay una transacción abierta, la operación se une a ella.
        if (context.Database.CurrentTransaction is not null)
            return await operation();

        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var result = await operation();
            await transaction.CommitAsync();
            return result;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
