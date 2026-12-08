using System.Linq.Expressions;
using ArtemisBankingPro.Core.Domain.Common;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

/// <summary>Operaciones de persistencia comunes a todas las entidades del dominio.</summary>
public interface IGenericRepository<TEntity> where TEntity : BaseEntity
{
    Task<TEntity?> GetByIdAsync(int id);
    Task<List<TEntity>> GetAllAsync();

    /// <summary>Consulta de solo lectura (sin tracking) para filtros, paginación e indicadores.</summary>
    IQueryable<TEntity> GetQueryable();

    Task<List<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate);
    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate);
    Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null);

    Task<TEntity> AddAsync(TEntity entity);
    Task UpdateAsync(TEntity entity);
    Task DeleteAsync(TEntity entity);
}
