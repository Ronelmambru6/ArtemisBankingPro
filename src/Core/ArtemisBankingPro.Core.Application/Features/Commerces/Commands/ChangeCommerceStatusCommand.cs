using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Features.Commerces.Commands;

/// <summary>
/// PATCH /api/commerce/{id}/status — al desactivar, su usuario queda inactivo;
/// al reactivar, el usuario NO se reactiva (debe restablecer su contraseña).
/// </summary>
public record ChangeCommerceStatusCommand(int Id, bool? Status, string AdminId) : IRequest<FeatureResult<NoData>>;

public class ChangeCommerceStatusCommandValidator : AbstractValidator<ChangeCommerceStatusCommand>
{
    public ChangeCommerceStatusCommandValidator()
    {
        RuleFor(c => c.Status).NotNull().WithMessage("El campo status es obligatorio.");
    }
}

public class ChangeCommerceStatusCommandHandler(
    IApiCommerceRepository repository,
    IUserService userService,
    IEnumerable<IValidator<ChangeCommerceStatusCommand>> validators,
    ILogger<ChangeCommerceStatusCommandHandler> logger)
    : IRequestHandler<ChangeCommerceStatusCommand, FeatureResult<NoData>>
{
    public async Task<FeatureResult<NoData>> Handle(ChangeCommerceStatusCommand request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<ChangeCommerceStatusCommand, NoData>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        if (await repository.GetByIdAsync(request.Id) is null)
            return FeatureResult<NoData>.Fail(FeatureErrorType.NotFound, "El comercio indicado no existe.");

        var activate = request.Status!.Value;
        var userId = await repository.SetActiveAsync(request.Id, activate);

        // Solo al desactivar se toca el usuario; al reactivar se mantiene inactivo.
        if (!activate && userId is not null)
            await userService.SetActiveAsync(userId, false);

        logger.LogInformation("API: comercio {CommerceId} {Action} por {AdminId}",
            request.Id, activate ? "activado" : "desactivado", request.AdminId);
        return FeatureResult<NoData>.Ok(new NoData());
    }
}
