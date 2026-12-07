using ArtemisBankingPro.Core.Application.Dtos.Api;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using AutoMapper;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.CreditCards.Queries;

/// <summary>GET /api/credit-card/{id}</summary>
public record GetCreditCardByIdQuery(int Id) : IRequest<CreditCardDetailApiDto>;

public class GetCreditCardByIdQueryHandler(IAdminCreditCardService service, IMapper mapper)
    : IRequestHandler<GetCreditCardByIdQuery, CreditCardDetailApiDto>
{
    public async Task<CreditCardDetailApiDto> Handle(GetCreditCardByIdQuery request, CancellationToken cancellationToken)
    {
        var detail = (await service.GetDetailAsync(request.Id)).Unwrap(AdminCreditCardService.CardNotFoundMessage);

        var response = mapper.Map<CreditCardDetailApiDto>(detail.Card);
        response.Consumptions = mapper.Map<List<CardConsumptionApiDto>>(detail.Consumptions);
        return response;
    }
}
