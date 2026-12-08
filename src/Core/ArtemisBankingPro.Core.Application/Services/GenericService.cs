using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Common;
using AutoMapper;

namespace ArtemisBankingPro.Core.Application.Services;

public class GenericService<TSaveDto, TDto, TEntity>(IGenericRepository<TEntity> repository, IMapper mapper)
    : IGenericService<TSaveDto, TDto, TEntity>
    where TSaveDto : class
    where TDto : class
    where TEntity : BaseEntity
{
    protected IGenericRepository<TEntity> Repository { get; } = repository;
    protected IMapper Mapper { get; } = mapper;

    public virtual async Task<TDto?> GetByIdAsync(int id)
    {
        var entity = await Repository.GetByIdAsync(id);
        return entity is null ? null : Mapper.Map<TDto>(entity);
    }

    public virtual async Task<List<TDto>> GetAllAsync()
    {
        var entities = await Repository.GetAllAsync();
        return Mapper.Map<List<TDto>>(entities);
    }

    public virtual async Task<TDto> AddAsync(TSaveDto saveDto)
    {
        var entity = Mapper.Map<TEntity>(saveDto);
        await Repository.AddAsync(entity);
        return Mapper.Map<TDto>(entity);
    }

    public virtual async Task<TDto?> UpdateAsync(int id, TSaveDto saveDto)
    {
        var entity = await Repository.GetByIdAsync(id);
        if (entity is null)
            return null;

        // Mapea sobre la entidad existente: los campos que el DTO no trae se conservan.
        Mapper.Map(saveDto, entity);
        await Repository.UpdateAsync(entity);
        return Mapper.Map<TDto>(entity);
    }

    public virtual async Task<bool> DeleteAsync(int id)
    {
        var entity = await Repository.GetByIdAsync(id);
        if (entity is null)
            return false;

        await Repository.DeleteAsync(entity);
        return true;
    }
}
