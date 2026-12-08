using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Users;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

/// <summary>Casos de uso de la Gestión de usuarios del administrador.</summary>
public interface IAdminUserService
{
    Task<PagedResultDto<UserDto>> GetUsersAsync(string? role, int page);
    Task<OperationResultDto<UserDto>> GetForEditAsync(string id, string currentAdminId);
    Task<OperationResultDto<UserDto>> GetForStatusChangeAsync(string id, string currentAdminId);

    /// <param name="activationUrl">URL absoluta de la pantalla de activación; se le agrega ?token=...</param>
    Task<OperationResultDto> CreateAsync(CreateUserDto dto, string currentAdminId, string activationUrl);
    Task<OperationResultDto> UpdateAsync(UpdateUserDto dto, string currentAdminId);
    Task<OperationResultDto> ChangeStatusAsync(string id, string currentAdminId);
}
