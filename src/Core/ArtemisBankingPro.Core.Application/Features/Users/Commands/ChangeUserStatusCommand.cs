using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Features.Users.Commands;

/// <summary>PATCH /api/users/{id}/status — el administrador no puede cambiar su propio estado (403).</summary>
public record ChangeUserStatusCommand(string Id, bool? Status, string AdminId) : IRequest<FeatureResult<NoData>>;

public class ChangeUserStatusCommandValidator : AbstractValidator<ChangeUserStatusCommand>
{
    public ChangeUserStatusCommandValidator()
    {
        RuleFor(c => c.Status).NotNull().WithMessage("El campo status es requerido.");
    }
}

public class ChangeUserStatusCommandHandler(
    IUserService userService,
    IEnumerable<IValidator<ChangeUserStatusCommand>> validators,
    ILogger<ChangeUserStatusCommandHandler> logger)
    : IRequestHandler<ChangeUserStatusCommand, FeatureResult<NoData>>
{
    public async Task<FeatureResult<NoData>> Handle(ChangeUserStatusCommand request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<ChangeUserStatusCommand, NoData>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        if (request.Id == request.AdminId)
            return FeatureResult<NoData>.Fail(FeatureErrorType.Forbidden, "No puede modificar el estado de su propia cuenta.");

        var user = await userService.GetByIdAsync(request.Id);
        if (user is null)
            return FeatureResult<NoData>.Fail(FeatureErrorType.NotFound, "El usuario indicado no existe.");

        var result = await userService.SetActiveAsync(user.Id, request.Status!.Value);
        if (!result.Success)
            return FeatureResult<NoData>.Fail(FeatureErrorType.BadRequest, result.Error!);

        logger.LogInformation("API: usuario {UserId} {Action} por {AdminId}",
            user.Id, request.Status.Value ? "activado" : "inactivado", request.AdminId);
        return FeatureResult<NoData>.Ok(new NoData());
    }
}
