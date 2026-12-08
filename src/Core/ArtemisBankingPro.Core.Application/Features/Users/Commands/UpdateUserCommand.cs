using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Features.Users.Commands;

/// <summary>PUT /api/users/{id} — el rol no se modifica; contraseña vacía = no se cambia.</summary>
public record UpdateUserCommand(string Id, UpdateUserRequest Body, string AdminId) : IRequest<FeatureResult<NoData>>;

public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(c => c.Body.FirstName).NotEmpty().WithMessage("El nombre es requerido.");
        RuleFor(c => c.Body.LastName).NotEmpty().WithMessage("El apellido es requerido.");
        RuleFor(c => c.Body.Identification).NotEmpty().WithMessage("La cédula es requerida.");
        RuleFor(c => c.Body.Email).NotEmpty().WithMessage("El correo electrónico es requerido.")
            .EmailAddress().WithMessage("El correo electrónico debe tener un formato válido.");
        RuleFor(c => c.Body.UserName).NotEmpty().WithMessage("El nombre de usuario es requerido.");

        When(c => !string.IsNullOrEmpty(c.Body.Password), () =>
        {
            RuleFor(c => c.Body.ConfirmPassword).NotEmpty().WithMessage("Debe confirmar la nueva contraseña.");
            RuleFor(c => c.Body.ConfirmPassword).Equal(c => c.Body.Password)
                .When(c => !string.IsNullOrEmpty(c.Body.ConfirmPassword))
                .WithMessage("La contraseña y la confirmación de contraseña deben coincidir.");
        });

        RuleFor(c => c.Body.AdditionalAmount).GreaterThanOrEqualTo(0)
            .When(c => c.Body.AdditionalAmount.HasValue)
            .WithMessage("El monto adicional no puede ser negativo.");
    }
}

public class UpdateUserCommandHandler(
    IUserService userService,
    IPrincipalAccountRepository accountRepository,
    IEnumerable<IValidator<UpdateUserCommand>> validators,
    ILogger<UpdateUserCommandHandler> logger)
    : IRequestHandler<UpdateUserCommand, FeatureResult<NoData>>
{
    public async Task<FeatureResult<NoData>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<UpdateUserCommand, NoData>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        var user = await userService.GetByIdAsync(request.Id);
        if (user is null)
            return FeatureResult<NoData>.Fail(FeatureErrorType.NotFound, "El usuario indicado no existe.");

        var body = request.Body;
        var conflict = await userService.FindConflictAsync(body.Identification!, body.Email!, body.UserName!, excludeUserId: user.Id);
        if (conflict != UserConflict.None)
            return UserFeatureHelpers.ConflictOnUpdate<NoData>(conflict);

        var updated = await userService.UpdateAsync(new UpdateUserDto
        {
            Id = user.Id,
            FirstName = body.FirstName!,
            LastName = body.LastName!,
            Identification = body.Identification!,
            Email = body.Email!,
            UserName = body.UserName!,
            Password = string.IsNullOrEmpty(body.Password) ? null : body.Password
        });
        if (!updated.Success)
            return FeatureResult<NoData>.Fail(FeatureErrorType.BadRequest, updated.Error!);

        // Monto adicional: Cliente o Comercio, solo si es mayor que cero.
        if (body.AdditionalAmount is > 0 && user.Role is "Cliente" or "Comercio")
        {
            var applied = await accountRepository.AddToPrincipalAccountAsync(user.Id, body.AdditionalAmount.Value, request.AdminId);
            if (!applied)
                return FeatureResult<NoData>.Fail(FeatureErrorType.BadRequest,
                    "El usuario no tiene una cuenta de ahorro principal activa.");
        }

        logger.LogInformation("API: usuario {UserId} actualizado por {AdminId}", user.Id, request.AdminId);
        return FeatureResult<NoData>.Ok(new NoData());
    }
}
