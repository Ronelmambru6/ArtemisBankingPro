using ArtemisBankingPro.Core.Application.Dtos.Dashboard;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace ArtemisBankingPro.Infrastructure.Identity.Services;

public class UserService(UserManager<AppUser> userManager) : IUserService
{
    public async Task<ClientStatusCountDto> CountClientsByStatusAsync()
    {
        var clients = await userManager.GetUsersInRoleAsync(nameof(Roles.Cliente));
        return new ClientStatusCountDto
        {
            Active = clients.Count(u => u.IsActive),
            Inactive = clients.Count(u => !u.IsActive)
        };
    }

    public async Task<IReadOnlyList<string>> GetActiveClientIdsAsync()
    {
        var clients = await userManager.GetUsersInRoleAsync(nameof(Roles.Cliente));
        return clients.Where(u => u.IsActive).Select(u => u.Id).ToList();
    }
}
