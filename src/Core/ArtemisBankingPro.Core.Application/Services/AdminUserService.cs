using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Services;

public class AdminUserService(
    IUserService userService,
    IPrincipalAccountRepository principalAccountRepository,
    IEmailService emailService,
    ILogger<AdminUserService> logger) : IAdminUserService
{
    public const int PageSize = 20;

    public const string UserNotFoundMessage = "El usuario seleccionado no existe.";
    public const string SelfEditMessage = "No puede editar su propia cuenta desde este módulo.";
    public const string SelfStatusMessage = "No puede modificar el estado de su propia cuenta.";
    public const string ActivationEmailFailedMessage = "No fue posible enviar el correo de activación. Intente nuevamente más tarde.";
    public const string AccountCreationFailedMessage = "No fue posible crear la cuenta de ahorro principal del cliente. El usuario no fue creado.";
    public const string NoPrincipalAccountMessage = "El cliente no tiene una cuenta de ahorro principal activa.";

    public Task<PagedResultDto<UserDto>> GetUsersAsync(string? role, int page) =>
        userService.GetWebUsersAsync(role, Math.Max(page, 1), PageSize);

    public async Task<OperationResultDto<UserDto>> GetForEditAsync(string id, string currentAdminId)
    {
        if (id == currentAdminId)
            return OperationResultDto<UserDto>.Fail(SelfEditMessage);

        var user = await userService.GetByIdAsync(id);
        return user is null || user.Role == nameof(Roles.Comercio)
            ? OperationResultDto<UserDto>.Fail(UserNotFoundMessage)
            : OperationResultDto<UserDto>.Ok(user);
    }

    public async Task<OperationResultDto<UserDto>> GetForStatusChangeAsync(string id, string currentAdminId)
    {
        if (id == currentAdminId)
            return OperationResultDto<UserDto>.Fail(SelfStatusMessage);

        var user = await userService.GetByIdAsync(id);
        return user is null || user.Role == nameof(Roles.Comercio)
            ? OperationResultDto<UserDto>.Fail(UserNotFoundMessage)
            : OperationResultDto<UserDto>.Ok(user);
    }

    public async Task<OperationResultDto> CreateAsync(CreateUserDto dto, string currentAdminId, string activationUrl)
    {
        var created = await userService.CreateAsync(dto);
        if (!created.Success)
            return OperationResultDto.Fail(created.Error!);

        var userId = created.Data!;

        // Todo cliente debe tener una cuenta de ahorro principal.
        if (dto.Role == nameof(Roles.Cliente))
        {
            try
            {
                await principalAccountRepository.CreatePrincipalAccountAsync(
                    userId, dto.InitialAmount ?? 0m, currentAdminId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error al crear la cuenta principal del cliente {UserName}; se revierte el usuario", dto.UserName);
                await userService.DeleteAsync(userId);
                return OperationResultDto.Fail(AccountCreationFailedMessage);
            }
        }

        logger.LogInformation("Usuario {UserName} creado con rol {Role} por el administrador {AdminId}",
            dto.UserName, dto.Role, currentAdminId);

        // El usuario ya existe; si el correo falla se informa, pero no se revierte la creación.
        try
        {
            var token = await userService.CreateActivationTokenAsync(userId);
            var link = $"{activationUrl}?token={Uri.EscapeDataString(token)}";
            await emailService.SendAsync(BuildActivationEmail(dto, link));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de activación a {UserName}", dto.UserName);
            return new OperationResultDto
            {
                Success = true,
                Message = "Usuario creado correctamente en estado inactivo.",
                Error = ActivationEmailFailedMessage
            };
        }

        return OperationResultDto.Ok("Usuario creado correctamente. Se envió el correo de activación.");
    }

    public async Task<OperationResultDto> UpdateAsync(UpdateUserDto dto, string currentAdminId)
    {
        if (dto.Id == currentAdminId)
            return OperationResultDto.Fail(SelfEditMessage);

        var current = await userService.GetByIdAsync(dto.Id);
        if (current is null || current.Role == nameof(Roles.Comercio))
            return OperationResultDto.Fail(UserNotFoundMessage);

        var updated = await userService.UpdateAsync(dto);
        if (!updated.Success)
            return updated;

        // Monto adicional: solo clientes y solo si es mayor que cero.
        if (current.Role == nameof(Roles.Cliente) && dto.AdditionalAmount is > 0)
        {
            var applied = await principalAccountRepository.AddToPrincipalAccountAsync(
                dto.Id, dto.AdditionalAmount.Value, currentAdminId);
            if (!applied)
                return new OperationResultDto
                {
                    Success = true,
                    Message = "Usuario actualizado correctamente.",
                    Error = NoPrincipalAccountMessage
                };

            logger.LogInformation("Monto adicional aplicado a la cuenta principal del usuario {UserId} por {AdminId}",
                dto.Id, currentAdminId);
        }

        logger.LogInformation("Usuario {UserId} actualizado por el administrador {AdminId}", dto.Id, currentAdminId);
        return OperationResultDto.Ok("Usuario actualizado correctamente.");
    }

    public async Task<OperationResultDto> ChangeStatusAsync(string id, string currentAdminId)
    {
        var check = await GetForStatusChangeAsync(id, currentAdminId);
        if (!check.Success)
            return OperationResultDto.Fail(check.Error!);

        var activate = !check.Data!.IsActive;
        var result = await userService.SetActiveAsync(id, activate);
        if (!result.Success)
            return result;

        logger.LogInformation("Usuario {UserId} {Action} por el administrador {AdminId}",
            id, activate ? "activado" : "inactivado", currentAdminId);

        return OperationResultDto.Ok(activate ? "Usuario activado correctamente." : "Usuario inactivado correctamente.");
    }

    private static EmailRequestDto BuildActivationEmail(CreateUserDto dto, string link)
    {
        var name = WebUtility.HtmlEncode($"{dto.FirstName} {dto.LastName}");
        var href = WebUtility.HtmlEncode(link);

        return new EmailRequestDto
        {
            To = dto.Email,
            Subject = "Activación de cuenta",
            Body = $"""
                <p>Hola {name},</p>
                <p>Su cuenta ha sido creada correctamente en Artemis Banking.</p>
                <p>Para activar su usuario, haga clic en el siguiente enlace:</p>
                <p><a href="{href}">{href}</a></p>
                <p>Si usted no esperaba la creación de esta cuenta, ignore este mensaje.</p>
                """
        };
    }
}
