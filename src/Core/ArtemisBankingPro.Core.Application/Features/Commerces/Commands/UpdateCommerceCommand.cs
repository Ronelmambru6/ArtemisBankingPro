using ArtemisBankingPro.Core.Application.Dtos.Commerces;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Features.Commerces.Commands;

/// <summary>PUT /api/commerce/{id} — actualiza datos; nunca el estado.</summary>
public record UpdateCommerceCommand(int Id, CommerceRequest Body, string AdminId) : IRequest<FeatureResult<NoData>>;

public class UpdateCommerceCommandValidator : AbstractValidator<UpdateCommerceCommand>
{
    public UpdateCommerceCommandValidator()
    {
        RuleFor(c => c.Body.Name).NotEmpty().WithMessage("El nombre del comercio es obligatorio.");
        RuleFor(c => c.Body.Email).NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico debe tener un formato válido.");
        RuleFor(c => c.Body.PhoneNumber).NotEmpty().WithMessage("El teléfono es obligatorio.");
        RuleFor(c => c.Body.Rnc).NotEmpty().WithMessage("El RNC es obligatorio.");
    }
}

public class UpdateCommerceCommandHandler(
    IApiCommerceRepository repository,
    IEnumerable<IValidator<UpdateCommerceCommand>> validators,
    ILogger<UpdateCommerceCommandHandler> logger)
    : IRequestHandler<UpdateCommerceCommand, FeatureResult<NoData>>
{
    public async Task<FeatureResult<NoData>> Handle(UpdateCommerceCommand request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<UpdateCommerceCommand, NoData>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        if (await repository.GetByIdAsync(request.Id) is null)
            return FeatureResult<NoData>.Fail(FeatureErrorType.NotFound, "El comercio indicado no existe.");

        var data = CommerceFeatureHelpers.ToData(request.Body);
        var conflict = await repository.FindConflictAsync(data.Rnc, data.Email, excludeId: request.Id);
        if (conflict != ApiCommerceConflict.None)
            return CommerceFeatureHelpers.Conflict<NoData>(conflict, isUpdate: true);

        await repository.UpdateAsync(request.Id, data);
        logger.LogInformation("API: comercio {CommerceId} actualizado por {AdminId}", request.Id, request.AdminId);
        return FeatureResult<NoData>.Ok(new NoData());
    }
}
