using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Dashboard;
using ArtemisBankingPro.Core.Application.Dtos.Users;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

/// <summary>Operaciones sobre usuarios de Identity.</summary>
public interface IUserService
{
    // Dashboard (#11)
    Task<ClientStatusCountDto> CountClientsByStatusAsync();
    Task<IReadOnlyList<string>> GetActiveClientIdsAsync();

    // Gestión de usuarios (#12)
    /// <summary>Usuarios de la Web App (sin Comercio), del más reciente al más antiguo.</summary>
    Task<PagedResultDto<UserDto>> GetWebUsersAsync(string? role, int page, int pageSize);
    Task<UserDto?> GetByIdAsync(string id);

    /// <summary>Crea el usuario INACTIVO con su rol. Data = Id del usuario creado.</summary>
    Task<OperationResultDto<string>> CreateAsync(CreateUserDto dto);
    Task<OperationResultDto> UpdateAsync(UpdateUserDto dto);
    Task<OperationResultDto> SetActiveAsync(string id, bool isActive);

    /// <summary>Elimina un usuario recién creado (para revertir si falla la creación de su cuenta).</summary>
    Task DeleteAsync(string id);

    /// <summary>Genera el token de activación (un solo uso) y lo guarda. Devuelve el token para el enlace.</summary>
    Task<string> CreateActivationTokenAsync(string userId);
}
