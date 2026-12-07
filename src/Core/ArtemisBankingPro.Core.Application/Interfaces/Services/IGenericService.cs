using ArtemisBankingPro.Core.Domain.Common;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

/// <summary>
/// CRUD básico sobre una entidad. Recibe un DTO de guardado y devuelve DTOs de lectura;
/// los servicios de negocio de cada módulo heredan de aquí y agregan sus reglas.
/// </summary>
public interface IGenericService<TSaveDto, TDto, TEntity>
    where TSaveDto : class
    where TDto : class
    where TEntity : BaseEntity
{
    Task<TDto?> GetByIdAsync(int id);
    Task<List<TDto>> GetAllAsync();
    Task<TDto> AddAsync(TSaveDto saveDto);

    /// <summary>Devuelve null si el registro no existe.</summary>
    Task<TDto?> UpdateAsync(int id, TSaveDto saveDto);

    /// <summary>Devuelve false si el registro no existe.</summary>
    Task<bool> DeleteAsync(int id);
}
