using ArtemisBankingPro.Core.Domain.Entities;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface ITransactionRepository : IGenericRepository<Transaction>
{
    /// <summary>Historial de una cuenta, del más reciente al más antiguo.</summary>
    Task<List<Transaction>> GetByAccountAsync(int savingsAccountId);

    /// <summary>Movimientos creados en el día indicado (para los indicadores).</summary>
    Task<List<Transaction>> GetByDateAsync(DateTime date);
}
