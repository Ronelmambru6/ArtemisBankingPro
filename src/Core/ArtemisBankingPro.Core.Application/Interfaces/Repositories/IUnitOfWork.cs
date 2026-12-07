namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

/// <summary>
/// Ejecuta varias operaciones de repositorio como una sola transacción: si una falla,
/// no se guarda ninguna (p. ej. débito y crédito de una transferencia).
/// </summary>
public interface IUnitOfWork
{
    Task ExecuteInTransactionAsync(Func<Task> operation);
    Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation);
}
