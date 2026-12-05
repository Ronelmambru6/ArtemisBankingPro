using ArtemisBankingPro.Core.Application.Dtos.Account;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Infrastructure.Identity.Services;

public class AccountService(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    ILogger<AccountService> logger) : IAccountService
{
    public const string InvalidCredentialsMessage = "Los datos de acceso son inválidos.";
    public const string InactiveAccountMessage =
        "Su cuenta se encuentra inactiva. Debe activar su cuenta mediante el enlace enviado a su correo electrónico registrado para poder acceder al sistema.";
    public const string NoWebAccessMessage = "Este usuario no tiene permisos para acceder a la aplicación web.";

    public static readonly string[] WebRoles =
        [nameof(Roles.Administrador), nameof(Roles.Cajero), nameof(Roles.Cliente)];

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
    {
        var user = await userManager.FindByNameAsync(request.UserName);
        if (user is null)
        {
            logger.LogWarning("Inicio de sesión fallido: usuario {UserName} no existe", request.UserName);
            return LoginResponseDto.Fail(InvalidCredentialsMessage);
        }

        var passwordCheck = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);
        if (!passwordCheck.Succeeded)
        {
            logger.LogWarning("Inicio de sesión fallido: contraseña incorrecta para {UserName}", user.UserName);
            return LoginResponseDto.Fail(InvalidCredentialsMessage);
        }

        if (!user.IsActive)
        {
            logger.LogWarning("Inicio de sesión rechazado: usuario {UserName} inactivo", user.UserName);
            return LoginResponseDto.Fail(InactiveAccountMessage);
        }

        var roles = await userManager.GetRolesAsync(user);
        var webRole = WebRoles.FirstOrDefault(roles.Contains);
        if (webRole is null)
        {
            logger.LogWarning("Inicio de sesión rechazado: {UserName} no tiene rol para la Web App ({Roles})",
                user.UserName, string.Join(",", roles));
            return LoginResponseDto.Fail(NoWebAccessMessage);
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        logger.LogInformation("Inicio de sesión exitoso: {UserName} con rol {Role}", user.UserName, webRole);

        return new LoginResponseDto
        {
            Success = true,
            UserId = user.Id,
            UserName = user.UserName,
            Role = webRole
        };
    }

    public async Task LogoutAsync()
    {
        await signInManager.SignOutAsync();
    }
}
