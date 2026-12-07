using System.Text.Json.Serialization;
using ArtemisBankingPro.Core.Application.Dtos.Api;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.CreditCards.Commands;

/// <summary>POST /api/credit-card</summary>
public record AssignCreditCardCommand(string? ClientId, decimal? CreditLimit) : IRequest<CreditCardApiDto>
{
    /// <summary>Administrador autenticado (lo asigna el controlador desde el JWT; no viene en el body).</summary>
    [JsonIgnore]
    public string AdminId { get; init; } = string.Empty;
}

public class AssignCreditCardCommandValidator : AbstractValidator<AssignCreditCardCommand>
{
    public AssignCreditCardCommandValidator()
    {
        RuleFor(x => x.ClientId).NotEmpty().WithMessage("El campo clientId es obligatorio.");
        RuleFor(x => x.CreditLimit).NotNull().WithMessage("El campo creditLimit es obligatorio.")
            .GreaterThan(0).WithMessage("El límite de crédito debe ser mayor que cero.");
    }
}

public class AssignCreditCardCommandHandler(IAdminCreditCardService service, IMapper mapper)
    : IRequestHandler<AssignCreditCardCommand, CreditCardApiDto>
{
    public async Task<CreditCardApiDto> Handle(AssignCreditCardCommand request, CancellationToken cancellationToken)
    {
        var result = await service.AssignForApiAsync(request.ClientId, request.CreditLimit, request.AdminId);
        return mapper.Map<CreditCardApiDto>(result.Unwrap(AdminCreditCardService.ClientNotFoundMessage));
    }
}
