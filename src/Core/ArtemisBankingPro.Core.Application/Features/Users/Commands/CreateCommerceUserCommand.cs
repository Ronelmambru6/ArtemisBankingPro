using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Features.Users.Commands;

/// <summary>POST /api/users/commerce/{commerceId} — crea el único usuario Comercio del comercio, INACTIVO.</summary>
public record CreateCommerceUserCommand(int CommerceId, CreateCommerceUserRequest Body, string AdminId)
    : IRequest<FeatureResult<CreatedCommerceUserResponse>>;

public class CreateCommerceUserCommandValidator : AbstractValidator<CreateCommerceUserCommand>
{
    public CreateCommerceUserCommandValidator()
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
        RuleFor(c => c.Body.InitialAmount).NotNull().WithMessage("El monto inicial es requerido.")
            .GreaterThanOrEqualTo(0).WithMessage("El monto inicial no puede ser negativo.");
    }
}

public class CreateCommerceUserCommandHandler(
    IUserService userService,
    ICommerceUserRepository commerceRepository,
    IPrincipalAccountRepository accountRepository,
    IEmailService emailService,
    IEnumerable<IValidator<CreateCommerceUserCommand>> validators,
    ILogger<CreateCommerceUserCommandHandler> logger)
    : IRequestHandler<CreateCommerceUserCommand, FeatureResult<CreatedCommerceUserResponse>>
{
    private const string CommerceRole = "Comercio";

    public async Task<FeatureResult<CreatedCommerceUserResponse>> Handle(CreateCommerceUserCommand request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<CreateCommerceUserCommand, CreatedCommerceUserResponse>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        var commerce = await commerceRepository.GetByIdAsync(request.CommerceId);
        if (commerce is null)
            return FeatureResult<CreatedCommerceUserResponse>.Fail(FeatureErrorType.NotFound, "El comercio indicado no existe.");
        if (commerce.UserId is not null)
            return FeatureResult<CreatedCommerceUserResponse>.Fail(FeatureErrorType.Conflict, "El comercio ya tiene un usuario asociado.");

        var body = request.Body;
        var conflict = await userService.FindConflictAsync(body.Identification!, body.Email!, body.UserName!, excludeUserId: null);
        if (conflict != UserConflict.None)
            return UserFeatureHelpers.ConflictOnCreate<CreatedCommerceUserResponse>(conflict);

        var created = await userService.CreateAsync(new CreateUserDto
        {
            FirstName = body.FirstName!,
            LastName = body.LastName!,
            Identification = body.Identification!,
            Email = body.Email!,
            UserName = body.UserName!,
            Password = body.Password!,
            Role = CommerceRole // El rol no viene en el body: siempre es Comercio
        });
        if (!created.Success)
            return FeatureResult<CreatedCommerceUserResponse>.Fail(FeatureErrorType.BadRequest, created.Error!);

        var userId = created.Data!;
        try
        {
            await accountRepository.CreatePrincipalAccountAsync(userId, body.InitialAmount!.Value, request.AdminId);
            await commerceRepository.AssignUserAsync(request.CommerceId, userId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al asociar el usuario {UserName} al comercio {CommerceId}; se revierte", body.UserName, request.CommerceId);
            await userService.DeleteAsync(userId);
            return FeatureResult<CreatedCommerceUserResponse>.Fail(FeatureErrorType.Conflict,
                "No fue posible asociar el usuario al comercio. El usuario no fue creado.");
        }

        try
        {
            var token = await userService.CreateActivationTokenAsync(userId);
            await emailService.SendAsync(UserFeatureHelpers.ActivationTokenEmail(body.Email!, $"{body.FirstName} {body.LastName}", token));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el token de activación al usuario {UserId}", userId);
        }

        logger.LogInformation("API: usuario de comercio {UserName} creado para el comercio {CommerceId} por {AdminId}",
            body.UserName, request.CommerceId, request.AdminId);

        return FeatureResult<CreatedCommerceUserResponse>.Ok(new CreatedCommerceUserResponse
        {
            Id = userId,
            UserName = body.UserName!,
            Email = body.Email!,
            Role = CommerceRole,
            CommerceId = request.CommerceId,
            IsActive = false
        });
    }
}
