using System.Text.Json.Serialization;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.HermesPay;

using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.HermesPay.Queries;

/// <summary>GET /pay/get-transactions/{commerceId}</summary>
public record GetCommerceTransactionsQuery(int CommerceId, int Page = 1, int PageSize = 20)
    : IRequest<HermesTransactionsPageResponse>
{
    /// <summary>Usuario y rol del JWT (los asigna el controlador).</summary>
    [JsonIgnore] public string UserId { get; init; } = string.Empty;
    [JsonIgnore] public bool IsAdministrator { get; init; }
}

public class GetCommerceTransactionsQueryValidator : AbstractValidator<GetCommerceTransactionsQuery>
{
    public GetCommerceTransactionsQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");
        RuleFor(q => q.PageSize).GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
            .LessThanOrEqualTo(20).WithMessage("El valor máximo permitido para pageSize es 20.");
    }
}

public class GetCommerceTransactionsQueryHandler(IHermesPayRepository repository, IMapper mapper)
    : IRequestHandler<GetCommerceTransactionsQuery, HermesTransactionsPageResponse>
{
    public async Task<HermesTransactionsPageResponse> Handle(GetCommerceTransactionsQuery request, CancellationToken cancellationToken)
    {
        var commerce = await HermesPayCommerceResolver.ResolveAsync(
            repository, request.IsAdministrator, request.UserId, request.CommerceId);

        // Un comercio sin usuario asociado no tiene cuenta donde recibir pagos: listado vacío.
        var page = commerce.UserId is null
            ? new PagedResultDto<HermesTransactionDto> { Page = request.Page, PageSize = request.PageSize }
            : await repository.GetReceivedPaymentsAsync(commerce.UserId, request.Page, request.PageSize);

        return new HermesTransactionsPageResponse
        {
            Page = page.Page,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords,
            CommerceId = commerce.Id,
            CommerceName = commerce.Name,
            Data = mapper.Map<List<HermesTransactionResponse>>(page.Data)
        };
    }
}
