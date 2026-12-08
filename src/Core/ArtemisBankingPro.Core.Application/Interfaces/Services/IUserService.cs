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

    // Gestión de cuentas de ahorro (#15) y demás módulos de productos
    /// <summary>Cliente (rol Cliente) con esa cédula, activo o inactivo.</summary>
    Task<UserDto?> GetClientByIdentificationAsync(string identification);

    /// <summary>Clientes activos; si se indica cédula, filtra por coincidencia parcial.</summary>
    Task<IReadOnlyList<UserDto>> GetActiveClientsAsync(string? identification);

    /// <summary>Nombre y apellido por Id de usuario.</summary>
    Task<IReadOnlyDictionary<string, string>> GetFullNamesAsync(IReadOnlyCollection<string> userIds);

    // API: Gestión de usuarios (#24)
    /// <summary>Usuarios con rol Comercio, del más reciente al más antiguo.</summary>
    Task<PagedResultDto<UserDto>> GetCommerceUsersAsync(int page, int pageSize);

    /// <summary>Indica si la cédula, el correo o el usuario ya pertenecen a otro usuario (409 en la API).</summary>
    Task<UserConflict> FindConflictAsync(string identification, string email, string userName, string? excludeUserId);
}
