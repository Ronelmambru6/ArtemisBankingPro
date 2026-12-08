using System.Linq.Expressions;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Common;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class GenericRepository<TEntity>(ApplicationContext context) : IGenericRepository<TEntity>
    where TEntity : BaseEntity
{
    protected ApplicationContext Context { get; } = context;
    protected DbSet<TEntity> Set => Context.Set<TEntity>();

    public virtual async Task<TEntity?> GetByIdAsync(int id) => await Set.FindAsync(id);

    public virtual Task<List<TEntity>> GetAllAsync() => Set.AsNoTracking().ToListAsync();

    public virtual IQueryable<TEntity> GetQueryable() => Set.AsNoTracking();

    public virtual Task<List<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate) =>
        Set.AsNoTracking().Where(predicate).ToListAsync();

    public virtual Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate) => Set.AnyAsync(predicate);

    public virtual Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null) =>
        predicate is null ? Set.CountAsync() : Set.CountAsync(predicate);

    public virtual async Task<TEntity> AddAsync(TEntity entity)
    {
        await Set.AddAsync(entity);
        await Context.SaveChangesAsync();
        return entity;
    }

    public virtual async Task UpdateAsync(TEntity entity)
    {
        // Si la entidad ya está siendo rastreada, SaveChanges detecta sus cambios sin más.
        if (Context.Entry(entity).State == EntityState.Detached)
            Set.Update(entity);

        await Context.SaveChangesAsync();
    }

    public virtual async Task DeleteAsync(TEntity entity)
    {
        Set.Remove(entity);
        await Context.SaveChangesAsync();
    }
}
