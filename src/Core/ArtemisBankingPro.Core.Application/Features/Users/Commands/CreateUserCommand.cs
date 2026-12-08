using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Features.Users.Commands;

/// <summary>POST /api/users — Administrador, Cajero o Cliente (nunca Comercio). Se crea INACTIVO.</summary>
public record CreateUserCommand(CreateUserRequest Body, string AdminId) : IRequest<FeatureResult<CreatedUserResponse>>;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(c => c.Body.FirstName).NotEmpty().WithMessage("El nombre es requerido.");
        RuleFor(c => c.Body.LastName).NotEmpty().WithMessage("El apellido es requerido.");
        RuleFor(c => c.Body.Identification).NotEmpty().WithMessage("La cédula es requerida.");
        RuleFor(c => c.Body.Email).NotEmpty().WithMessage("El correo electrónico es requerido.")
            .EmailAddress().WithMessage("El correo electrónico debe tener un formato válido.");
        RuleFor(c => c.Body.UserName).NotEmpty().WithMessage("El nombre de usuario es requerido.");
        RuleFor(c => c.Body.Password).NotEmpty().WithMessage("La contraseña es requerida.");
        RuleFor(c => c.Body.ConfirmPassword).NotEmpty().WithMessage("La confirmación de contraseña es requerida.")
            .Equal(c => c.Body.Password).WithMessage("La contraseña y la confirmación de contraseña deben coincidir.");
        RuleFor(c => c.Body.Role).NotEmpty().WithMessage("El tipo de usuario es requerido.")
            .Must(r => UserFeatureHelpers.NormalizeWebRole(r) is not null)
            .WithMessage("El tipo de usuario debe ser Administrador, Cajero o Cliente.");
        RuleFor(c => c.Body.InitialAmount).GreaterThanOrEqualTo(0)
            .When(c => c.Body.InitialAmount.HasValue)
            .WithMessage("El monto inicial no puede ser negativo.");
    }
}

public class CreateUserCommandHandler(
    IUserService userService,
    IPrincipalAccountRepository accountRepository,
    IEmailService emailService,
    IEnumerable<IValidator<CreateUserCommand>> validators,
    ILogger<CreateUserCommandHandler> logger)
    : IRequestHandler<CreateUserCommand, FeatureResult<CreatedUserResponse>>
{
    public async Task<FeatureResult<CreatedUserResponse>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<CreateUserCommand, CreatedUserResponse>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        var body = request.Body;
        var role = UserFeatureHelpers.NormalizeWebRole(body.Role)!;

        var conflict = await userService.FindConflictAsync(body.Identification!, body.Email!, body.UserName!, excludeUserId: null);
        if (conflict != UserConflict.None)
            return UserFeatureHelpers.ConflictOnCreate<CreatedUserResponse>(conflict);

        var created = await userService.CreateAsync(new CreateUserDto
        {
            FirstName = body.FirstName!,
            LastName = body.LastName!,
            Identification = body.Identification!,
            Email = body.Email!,
            UserName = body.UserName!,
            Password = body.Password!,
            Role = role
        });
        if (!created.Success)
            return FeatureResult<CreatedUserResponse>.Fail(FeatureErrorType.BadRequest, created.Error!);

        var userId = created.Data!;

        if (role == "Cliente")
        {
            try
            {
                await accountRepository.CreatePrincipalAccountAsync(userId, body.InitialAmount ?? 0m, request.AdminId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error al crear la cuenta principal de {UserName}; se revierte el usuario", body.UserName);
                await userService.DeleteAsync(userId);
                return FeatureResult<CreatedUserResponse>.Fail(FeatureErrorType.BadRequest,
                    "No fue posible crear la cuenta de ahorro principal del cliente. El usuario no fue creado.");
            }
        }

        await SendActivationTokenAsync(userId, body.Email!, $"{body.FirstName} {body.LastName}");
        logger.LogInformation("API: usuario {UserName} creado con rol {Role} por {AdminId}", body.UserName, role, request.AdminId);

        return FeatureResult<CreatedUserResponse>.Ok(new CreatedUserResponse
        {
            Id = userId,
            UserName = body.UserName!,
            Email = body.Email!,
            Role = role,
            IsActive = false
        });
    }

    private async Task SendActivationTokenAsync(string userId, string email, string fullName)
    {
        try
        {
            var token = await userService.CreateActivationTokenAsync(userId);
            await emailService.SendAsync(UserFeatureHelpers.ActivationTokenEmail(email, fullName, token));
        }
        catch (Exception ex)
        {
            // El usuario queda creado; el error se registra.
            logger.LogError(ex, "No se pudo enviar el token de activación al usuario {UserId}", userId);
        }
    }
}
