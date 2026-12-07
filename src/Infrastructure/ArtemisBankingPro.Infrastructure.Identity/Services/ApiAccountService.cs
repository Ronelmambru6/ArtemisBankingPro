using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Exceptions;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Constants;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Infrastructure.Identity.Services;

public class ApiAccountService(
    UserManager<AppUser> userManager,
    UserActionTokenService tokenService,
    JwtTokenService jwtTokenService,
    IEmailService emailService,
    ILogger<ApiAccountService> logger) : IApiAccountService
{
    /// <summary>Roles que pueden usar la Web API (independientes de los de la Web App).</summary>
    public static readonly string[] ApiRoles = [nameof(Roles.Administrador), nameof(Roles.Comercio)];

    public const string NoApiRoleMessage = "Este usuario no tiene un rol permitido para utilizar la API.";
    public const string AccountAlreadyActiveMessage = "La cuenta asociada al token ya se encuentra activa.";
    public const string UserIdNotFoundMessage = "No existe un usuario con el identificador indicado.";
    public const string TokenNotOfUserMessage = "El token no corresponde al usuario indicado.";

    public async Task<string> LoginAsync(string userName, string password)
    {
        var user = await userManager.FindByNameAsync(userName);
        if (user is null || !await userManager.CheckPasswordAsync(user, password))
        {
            logger.LogWarning("Login API fallido: credenciales inválidas para {UserName}", userName);
            throw new UnauthorizedException(SecurityMessages.ApiInvalidCredentials);
        }

        if (!user.IsActive)
        {
            logger.LogWarning("Login API rechazado: {UserName} está inactivo", user.UserName);
            throw new UnauthorizedException(SecurityMessages.ApiInactiveAccount);
        }

        var role = await GetApiRoleAsync(user);
        if (role is null)
        {
            logger.LogWarning("Login API rechazado: {UserName} no tiene un rol permitido para la API", user.UserName);
            throw new ForbiddenException(SecurityMessages.ApiForbidden);
        }

        logger.LogInformation("Login API exitoso: {UserName} con rol {Role}", user.UserName, role);
        return jwtTokenService.Create(user, role);
    }

    public async Task ConfirmAccountAsync(string token)
    {
        var validation = await tokenService.ValidateAsync(token, UserTokenType.AccountActivation);
        if (validation.Status != TokenValidationStatus.Valid)
            throw new BusinessException(validation.Status == TokenValidationStatus.Used
                ? AccountService.ActivationTokenUsedMessage
                : AccountService.ActivationTokenInvalidMessage);

        var tokenEntity = validation.Token!;
        var user = tokenEntity.User;

        if (user.IsActive)
            throw new BusinessException(AccountAlreadyActiveMessage);

        UserActionTokenService.MarkAsUsed(tokenEntity);
        user.IsActive = true;
        user.EmailConfirmed = true;

        var update = await userManager.UpdateAsync(user); // Guarda también el token (mismo contexto)
        if (!update.Succeeded)
            throw new BusinessException(string.Join(" ", update.Errors.Select(e => e.Description)));

        logger.LogInformation("Cuenta confirmada desde la API para {UserName}", user.UserName);
    }

    public async Task RequestPasswordResetTokenAsync(string userName)
    {
        var user = await userManager.FindByNameAsync(userName)
                   ?? throw new BusinessException(AccountService.UserNotFoundMessage);

        if (string.IsNullOrWhiteSpace(user.Email))
            throw new BusinessException(AccountService.NoEmailMessage);

        if (await GetApiRoleAsync(user) is null)
            throw new BusinessException(NoApiRoleMessage);

        var wasActive = user.IsActive;

        // Inactivar temporalmente, generar el token, asociarlo y guardar su fecha (un solo SaveChanges).
        user.IsActive = false;
        var token = await tokenService.CreateAsync(user.Id, UserTokenType.PasswordReset, AccountService.ResetTokenLifetime);
        var update = await userManager.UpdateAsync(user);
        if (!update.Succeeded)
            throw new BusinessException(AccountService.ResetEmailFailedMessage);

        try
        {
            // En la API el token va directamente en el cuerpo del correo, no como enlace.
            await emailService.SendAsync(BuildResetTokenEmail(user, token));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el token de restablecimiento a {UserName}", user.UserName);

            var created = await tokenService.ValidateAsync(token, UserTokenType.PasswordReset);
            if (created.Token is not null)
                UserActionTokenService.Revoke(created.Token);
            user.IsActive = wasActive;
            await userManager.UpdateAsync(user);

            throw new BusinessException(AccountService.ResetEmailFailedMessage);
        }

        logger.LogInformation("Token de restablecimiento generado desde la API para {UserName}", user.UserName);
    }

    public async Task ResetPasswordAsync(string userId, string token, string password)
    {
        var user = await userManager.FindByIdAsync(userId)
                   ?? throw new BusinessException(UserIdNotFoundMessage);

        var validation = await tokenService.ValidateAsync(token, UserTokenType.PasswordReset);
        if (validation.Status != TokenValidationStatus.Valid)
            throw new BusinessException(validation.Status switch
            {
                TokenValidationStatus.Expired => AccountService.ResetTokenExpiredMessage,
                TokenValidationStatus.Used => AccountService.ResetTokenUsedMessage,
                _ => AccountService.ResetTokenInvalidMessage
            });

        var tokenEntity = validation.Token!;
        if (tokenEntity.UserId != user.Id)
            throw new BusinessException(TokenNotOfUserMessage);

        // Identity aplica la política de contraseñas y renueva el security stamp.
        var identityToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, identityToken, password);
        if (!result.Succeeded)
            throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));

        UserActionTokenService.MarkAsUsed(tokenEntity);
        user.IsActive = true;
        await userManager.UpdateAsync(user); // Guarda también el token marcado

        logger.LogInformation("Contraseña restablecida desde la API para {UserName}", user.UserName);
    }

    private async Task<string?> GetApiRoleAsync(AppUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return ApiRoles.FirstOrDefault(roles.Contains);
    }

    private static EmailRequestDto BuildResetTokenEmail(AppUser user, string token)
    {
        var name = WebUtility.HtmlEncode(user.FullName);

        return new EmailRequestDto
        {
            To = user.Email!,
            Subject = "Token de restablecimiento de contraseña",
            Body = $"""
                <p>Hola {name},</p>
                <p>Se ha generado un token para restablecer la contraseña de su cuenta.</p>
                <p>Token de restablecimiento:</p>
                <p><strong>{WebUtility.HtmlEncode(token)}</strong></p>
                <p>Utilice este token en el endpoint correspondiente para completar el cambio de contraseña.</p>
                <p>Si usted no solicitó este cambio, ignore este mensaje.</p>
                """
        };
    }
}
