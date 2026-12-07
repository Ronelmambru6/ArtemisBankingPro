using ArtemisBankingPro.Core.Application.Dtos.Api;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.CreditCards.Queries;

/// <summary>GET /api/credit-card</summary>
public record GetCreditCardsQuery(int Page = 1, int PageSize = 20, string? Status = null, string? Identification = null)
    : IRequest<PagedResultDto<CreditCardApiDto>>;

public class GetCreditCardsQueryValidator : AbstractValidator<GetCreditCardsQuery>
{
    private static readonly string[] AllowedStatus = ["activa", "cancelada", "todas"];

    public GetCreditCardsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");
        RuleFor(x => x.PageSize).GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
            .LessThanOrEqualTo(20).WithMessage("El valor máximo permitido para pageSize es 20.");
        RuleFor(x => x.Status)
            .Must(s => s is null || AllowedStatus.Contains(s.Trim().ToLowerInvariant()))
            .WithMessage("El parámetro status solo puede tener los valores activa, cancelada o todas.");
    }
}

public class GetCreditCardsQueryHandler(IAdminCreditCardService service, IMapper mapper)
    : IRequestHandler<GetCreditCardsQuery, PagedResultDto<CreditCardApiDto>>
{
    public async Task<PagedResultDto<CreditCardApiDto>> Handle(GetCreditCardsQuery request, CancellationToken cancellationToken)
    {
        // Por defecto activas; si se busca por cédula sin estado, activas primero y luego canceladas.
        var search = new CreditCardSearchDto
        {
            Identification = request.Identification,
            Status = request.Status?.Trim().ToLowerInvariant() switch
            {
                "activa" => "Activas",
                "cancelada" => "Canceladas",
                "todas" => "Todas",
                _ => null
            }
        };

        var result = await service.SearchAsync(search, request.Page, request.PageSize);

        // Una cédula sin cliente o sin tarjetas devuelve un listado vacío (el API no responde 404 en el listado).
        if (!result.Success)
            return new PagedResultDto<CreditCardApiDto> { Page = request.Page, PageSize = request.PageSize };

        return result.Data!.MapPage<CreditCardListItemDto, CreditCardApiDto>(mapper);
    }
}
