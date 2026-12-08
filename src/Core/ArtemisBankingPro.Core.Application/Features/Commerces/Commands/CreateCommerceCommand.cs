using ArtemisBankingPro.Core.Application.Dtos.Commerces;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Features.Commerces.Commands;

/// <summary>POST /api/commerce — se crea Activo y sin usuario (el usuario se crea en /api/users/commerce/{id}).</summary>
public record CreateCommerceCommand(CommerceRequest Body, string AdminId) : IRequest<FeatureResult<CreatedCommerceResponse>>;

public class CreateCommerceCommandValidator : AbstractValidator<CreateCommerceCommand>
{
    public CreateCommerceCommandValidator()
    {
        RuleFor(c => c.Body.Name).NotEmpty().WithMessage("El nombre del comercio es obligatorio.");
        RuleFor(c => c.Body.Email).NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico debe tener un formato válido.");
        RuleFor(c => c.Body.PhoneNumber).NotEmpty().WithMessage("El teléfono es obligatorio.");
        RuleFor(c => c.Body.Rnc).NotEmpty().WithMessage("El RNC es obligatorio.");
    }
}

public class CreateCommerceCommandHandler(
    IApiCommerceRepository repository,
    IEnumerable<IValidator<CreateCommerceCommand>> validators,
    ILogger<CreateCommerceCommandHandler> logger)
    : IRequestHandler<CreateCommerceCommand, FeatureResult<CreatedCommerceResponse>>
{
    public async Task<FeatureResult<CreatedCommerceResponse>> Handle(CreateCommerceCommand request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<CreateCommerceCommand, CreatedCommerceResponse>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        var data = CommerceFeatureHelpers.ToData(request.Body);
        var conflict = await repository.FindConflictAsync(data.Rnc, data.Email, excludeId: null);
        if (conflict != ApiCommerceConflict.None)
            return CommerceFeatureHelpers.Conflict<CreatedCommerceResponse>(conflict, isUpdate: false);

        var created = await repository.CreateAsync(data, request.AdminId);
        logger.LogInformation("API: comercio {CommerceId} ({Rnc}) creado por {AdminId}", created.Id, created.Rnc, request.AdminId);

        return FeatureResult<CreatedCommerceResponse>.Ok(new CreatedCommerceResponse
        {
            Id = created.Id,
            Name = created.Name,
            Description = created.Description,
            Email = created.Email,
            PhoneNumber = created.PhoneNumber,
            Rnc = created.Rnc,
            IsActive = created.IsActive,
            CreatedAt = created.CreatedAt
        });
    }
}
