using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Account;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Infrastructure.Identity.Services;

public class AccountService(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    UserActionTokenService tokenService,
    IEmailService emailService,
    ILogger<AccountService> logger) : IAccountService
{
    // ---- Login (#5) ----
    public const string InvalidCredentialsMessage = "Los datos de acceso son inválidos.";
    public const string InactiveAccountMessage =
        "Su cuenta se encuentra inactiva. Debe activar su cuenta mediante el enlace enviado a su correo electrónico registrado para poder acceder al sistema.";
    public const string NoWebAccessMessage = "Este usuario no tiene permisos para acceder a la aplicación web.";

    // ---- Restablecimiento de contraseña (#7) ----
    public static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(30);
    public const string UserNotFoundMessage = "No existe un usuario registrado con este nombre de usuario.";
    public const string NoEmailMessage =
        "Este usuario no tiene un correo electrónico registrado. No es posible enviar la solicitud de restablecimiento.";
    public const string ResetRequestSentMessage =
        "Se ha enviado un enlace de restablecimiento de contraseña al correo electrónico registrado.";
    public const string ResetEmailFailedMessage =
        "No fue posible enviar el correo de restablecimiento. Intente nuevamente más tarde.";
    public const string ResetTokenInvalidMessage = "El enlace de restablecimiento no es válido.";
    public const string ResetTokenExpiredMessage =
        "El enlace de restablecimiento ha expirado. Solicite un nuevo restablecimiento de contraseña.";
    public const string ResetTokenUsedMessage = "Este enlace de restablecimiento ya fue utilizado.";
    public const string PasswordResetSuccessMessage =
        "Su contraseña ha sido restablecida correctamente. Ya puede iniciar sesión.";

    // ---- Activación de cuenta (#6) ----
    public const string ActivationSuccessMessage = "Su cuenta ha sido activada correctamente. Ya puede iniciar sesión.";
    public const string ActivationTokenInvalidMessage = "El enlace de activación no es válido.";
    public const string ActivationTokenUsedMessage = "Este enlace de activación ya fue utilizado.";
    public const string ActivationUserNotFoundMessage = "No se encontró el usuario al que se le enviará el enlace de activación.";
    public const string ActivationNoEmailMessage =
        "El usuario no tiene un correo electrónico registrado. No es posible enviar el enlace de activación.";
    public const string ActivationEmailFailedMessage =
        "No fue posible enviar el correo de activación. Intente nuevamente más tarde.";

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

        var webRole = await GetWebRoleAsync(user);
        if (webRole is null)
        {
            logger.LogWarning("Inicio de sesión rechazado: {UserName} no tiene rol para la Web App", user.UserName);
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

    public async Task<OperationResultDto> ForgotPasswordAsync(ForgotPasswordRequestDto request)
    {
        var user = await userManager.FindByNameAsync(request.UserName);
        if (user is null)
            return OperationResultDto.Fail(UserNotFoundMessage);

        if (string.IsNullOrWhiteSpace(user.Email))
            return OperationResultDto.Fail(NoEmailMessage);

        if (await GetWebRoleAsync(user) is null)
            return OperationResultDto.Fail(NoWebAccessMessage);

        var wasActive = user.IsActive;

        // 1-4: desactivar, generar token, asociarlo y guardar fecha (todo en un SaveChanges).
        user.IsActive = false;
        var token = await tokenService.CreateAsync(user.Id, UserTokenType.PasswordReset, ResetTokenLifetime);
        var update = await userManager.UpdateAsync(user);
        if (!update.Succeeded)
            return OperationResultDto.Fail(ResetEmailFailedMessage);

        // 5: enviar el correo con el enlace.
        var link = $"{request.ResetPasswordUrl}?token={Uri.EscapeDataString(token)}";
        try
        {
            await emailService.SendAsync(BuildResetEmail(user, link));
        }
        catch (Exception ex)
        {
            // Si el correo no sale, el usuario no podría restablecer: se revierte la solicitud.
            logger.LogError(ex, "No se pudo enviar el correo de restablecimiento a {UserName}", user.UserName);
            var created = await tokenService.ValidateAsync(token, UserTokenType.PasswordReset);
            if (created.Token is not null)
                UserActionTokenService.Revoke(created.Token);
            user.IsActive = wasActive;
            await userManager.UpdateAsync(user);
            return OperationResultDto.Fail(ResetEmailFailedMessage);
        }

        logger.LogInformation("Solicitud de restablecimiento de contraseña generada para {UserName}", user.UserName);
        return OperationResultDto.Ok(ResetRequestSentMessage);
    }

    public async Task<OperationResultDto> ValidateResetPasswordTokenAsync(string token)
    {
        var validation = await tokenService.ValidateAsync(token, UserTokenType.PasswordReset);
        return validation.Status == TokenValidationStatus.Valid
            ? OperationResultDto.Ok()
            : OperationResultDto.Fail(MessageFor(validation.Status));
    }

    public async Task<OperationResultDto> ResetPasswordAsync(ResetPasswordRequestDto request)
    {
        var validation = await tokenService.ValidateAsync(request.Token, UserTokenType.PasswordReset);
        if (validation.Status != TokenValidationStatus.Valid)
            return OperationResultDto.Fail(MessageFor(validation.Status));

        var tokenEntity = validation.Token!;
        var user = tokenEntity.User;

        // Usa el mecanismo de Identity para aplicar la política de contraseñas
        // y renovar el security stamp (invalida sesiones abiertas).
        var identityToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, identityToken, request.Password);
        if (!result.Succeeded)
            return OperationResultDto.Fail(string.Join(" ", result.Errors.Select(e => e.Description)));

        UserActionTokenService.MarkAsUsed(tokenEntity);
        user.IsActive = true;
        await userManager.UpdateAsync(user); // Guarda también el token marcado (mismo contexto)

        logger.LogInformation("Contraseña restablecida para {UserName}", user.UserName);
        return OperationResultDto.Ok(PasswordResetSuccessMessage);
    }

    public async Task<OperationResultDto> SendActivationEmailAsync(string userId, string activationUrl)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return OperationResultDto.Fail(ActivationUserNotFoundMessage);

        if (string.IsNullOrWhiteSpace(user.Email))
            return OperationResultDto.Fail(ActivationNoEmailMessage);

        // Token único, asociado al usuario y sin vencimiento. Crear uno nuevo invalida los pendientes.
        var token = await tokenService.CreateAsync(user.Id, UserTokenType.AccountActivation);
        await tokenService.SaveChangesAsync();

        var link = $"{activationUrl}?token={Uri.EscapeDataString(token)}";
        try
        {
            await emailService.SendAsync(BuildActivationEmail(user, link));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de activación a {UserName}", user.UserName);
            var created = await tokenService.ValidateAsync(token, UserTokenType.AccountActivation);
            if (created.Token is not null)
            {
                UserActionTokenService.Revoke(created.Token);
                await tokenService.SaveChangesAsync();
            }
            return OperationResultDto.Fail(ActivationEmailFailedMessage);
        }

        logger.LogInformation("Enlace de activación enviado a {UserName}", user.UserName);
        return OperationResultDto.Ok();
    }

    public async Task<OperationResultDto> ActivateAccountAsync(string token)
    {
        var validation = await tokenService.ValidateAsync(token, UserTokenType.AccountActivation);
        if (validation.Status != TokenValidationStatus.Valid)
        {
            logger.LogWarning("Activación rechazada: token {Status}", validation.Status);
            return OperationResultDto.Fail(ActivationMessageFor(validation.Status));
        }

        var tokenEntity = validation.Token!;
        var user = tokenEntity.User;

        UserActionTokenService.MarkAsUsed(tokenEntity);
        user.IsActive = true;
        user.EmailConfirmed = true;
        var update = await userManager.UpdateAsync(user); // Guarda también el token (mismo contexto)
        if (!update.Succeeded)
            return OperationResultDto.Fail(string.Join(" ", update.Errors.Select(e => e.Description)));

        logger.LogInformation("Cuenta activada para {UserName}", user.UserName);
        return OperationResultDto.Ok(ActivationSuccessMessage);
    }

    private async Task<string?> GetWebRoleAsync(AppUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return WebRoles.FirstOrDefault(roles.Contains);
    }

    private static string MessageFor(TokenValidationStatus status) => status switch
    {
        TokenValidationStatus.Expired => ResetTokenExpiredMessage,
        TokenValidationStatus.Used => ResetTokenUsedMessage,
        _ => ResetTokenInvalidMessage
    };

    // Los tokens de activación no vencen, por eso "vencido" no se distingue de "no válido".
    private static string ActivationMessageFor(TokenValidationStatus status) => status switch
    {
        TokenValidationStatus.Used => ActivationTokenUsedMessage,
        _ => ActivationTokenInvalidMessage
    };

    private static EmailRequestDto BuildActivationEmail(AppUser user, string link)
    {
        var name = WebUtility.HtmlEncode(user.FullName);
        var href = WebUtility.HtmlEncode(link);

        return new EmailRequestDto
        {
            To = user.Email!,
            Subject = "Activación de cuenta",
            Body = $"""
                <p>Hola {name},</p>
                <p>Se ha creado una cuenta para usted en Artemis Banking Pro.</p>
                <p>Para activarla, haga clic en el siguiente enlace:</p>
                <p><a href="{href}">{href}</a></p>
                <p>Este enlace solo puede utilizarse una vez.</p>
                <p>Si usted no esperaba este mensaje, ignórelo.</p>
                """
        };
    }

    private static EmailRequestDto BuildResetEmail(AppUser user, string link)
    {
        var name = WebUtility.HtmlEncode(user.FullName);
        var href = WebUtility.HtmlEncode(link);

        return new EmailRequestDto
        {
            To = user.Email!,
            Subject = "Restablecimiento de contraseña",
            Body = $"""
                <p>Hola {name},</p>
                <p>Hemos recibido una solicitud para restablecer la contraseña de su cuenta.</p>
                <p>Para continuar, haga clic en el siguiente enlace:</p>
                <p><a href="{href}">{href}</a></p>
                <p>Este enlace tendrá una vigencia de 30 minutos.</p>
                <p>Si usted no solicitó este cambio, ignore este mensaje.</p>
                """
        };
    }
}
