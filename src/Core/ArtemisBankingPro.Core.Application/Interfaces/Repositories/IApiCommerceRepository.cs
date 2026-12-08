using ArtemisBankingPro.Core.Application.Dtos.Commerces;
using ArtemisBankingPro.Core.Application.Dtos.Common;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

/// <summary>Gestión de comercios desde la API (#27).</summary>
public interface IApiCommerceRepository
{
    /// <param name="isActive">null = todos.</param>
    Task<PagedResultDto<ApiCommerceDto>> GetPagedAsync(bool? isActive, int page, int pageSize);
    Task<ApiCommerceDto?> GetByIdAsync(int id);

    /// <summary>¿El RNC o el correo ya pertenecen a otro comercio?</summary>
    Task<ApiCommerceConflict> FindConflictAsync(string rnc, string email, int? excludeId);

    Task<ApiCommerceDto> CreateAsync(ApiCommerceDataDto data, string adminId);
    Task UpdateAsync(int id, ApiCommerceDataDto data);

    /// <summary>Cambia el estado. Devuelve el Id del usuario asociado (si tiene).</summary>
    Task<string?> SetActiveAsync(int id, bool isActive);
}
