using ArtemisBankingPro.Core.Domain.Constants;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace ArtemisBankingPro.Infrastructure.Identity.Seeds;

/// <summary>Crea los roles y los usuarios de prueba. Es idempotente: no duplica si ya existen.</summary>
public static class IdentitySeeder
{
    public const string DefaultPassword = "123P@$$word!";

    public static async Task SeedAsync(UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in Enum.GetNames<Roles>())
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await CreateUserAsync(userManager, Roles.Administrador, new AppUser
        {
            Id = DefaultUserIds.Admin,
            UserName = "admin",
            Email = "admin@artemisbank.com",
            FirstName = "Ana",
            LastName = "Administradora",
            Identification = "00100000001"
        });

        await CreateUserAsync(userManager, Roles.Cajero, new AppUser
        {
            Id = DefaultUserIds.Cashier,
            UserName = "cajero",
            Email = "cajero@artemisbank.com",
            FirstName = "Carlos",
            LastName = "Cajero",
            Identification = "00100000002"
        });

        await CreateUserAsync(userManager, Roles.Cliente, new AppUser
        {
            Id = DefaultUserIds.Client,
            UserName = "cliente",
            Email = "cliente@artemisbank.com",
            FirstName = "María",
            LastName = "Gómez",
            Identification = "00100000003"
        });

        await CreateUserAsync(userManager, Roles.Comercio, new AppUser
        {
            Id = DefaultUserIds.Commerce,
            UserName = "comercio",
            Email = "comercio@artemisbank.com",
            FirstName = "Tienda",
            LastName = "Demo",
            Identification = "101999999"
        });
    }

    private static async Task CreateUserAsync(UserManager<AppUser> userManager, Roles role, AppUser user)
    {
        if (await userManager.FindByIdAsync(user.Id) is not null)
            return;

        // Los usuarios de seeding quedan activos para permitir el acceso inicial.
        user.IsActive = true;
        user.EmailConfirmed = true;

        var result = await userManager.CreateAsync(user, DefaultPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"No se pudo crear el usuario de prueba '{user.UserName}': " +
                string.Join(" ", result.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(user, role.ToString());
    }
}
