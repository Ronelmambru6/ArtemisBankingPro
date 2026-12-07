using System.Text.Json.Serialization;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.CreditCards.Commands;

/// <summary>PATCH /api/credit-card/{id}/limit</summary>
public record UpdateCreditCardLimitCommand(decimal? CreditLimit) : IRequest
{
    /// <summary>Id de la tarjeta (viene en la ruta; no en el body).</summary>
    [JsonIgnore]
    public int Id { get; init; }
}

public class UpdateCreditCardLimitCommandValidator : AbstractValidator<UpdateCreditCardLimitCommand>
{
    public UpdateCreditCardLimitCommandValidator()
    {
        RuleFor(x => x.CreditLimit).NotNull().WithMessage("El campo creditLimit es obligatorio.")
            .GreaterThan(0).WithMessage("El límite de la tarjeta debe ser mayor que cero.");
    }
}

public class UpdateCreditCardLimitCommandHandler(IAdminCreditCardService service)
    : IRequestHandler<UpdateCreditCardLimitCommand>
{
    public async Task Handle(UpdateCreditCardLimitCommand request, CancellationToken cancellationToken) =>
        (await service.UpdateLimitAsync(request.Id, request.CreditLimit))
            .EnsureSuccess(AdminCreditCardService.CardNotFoundMessage);
}
