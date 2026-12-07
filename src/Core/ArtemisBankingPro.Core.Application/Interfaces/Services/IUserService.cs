using ArtemisBankingPro.Core.Application.Dtos.Dashboard;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

/// <summary>Consultas de usuarios (Identity). La Gestión de usuarios (#12) agrega aquí sus operaciones.</summary>
public interface IUserService
{
    Task<ClientStatusCountDto> CountClientsByStatusAsync();

    Task<IReadOnlyList<string>> GetActiveClientIdsAsync();
}
