using ArtemisBankingPro.Core.Application.Dtos.Commerces;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Commerces.Queries;

/// <summary>GET /api/commerce — por defecto activos, del más reciente al más antiguo.</summary>
public record GetCommercesQuery(int Page = 1, int PageSize = 20, string? Status = null)
    : IRequest<FeatureResult<PagedResultDto<CommerceListItemResponse>>>;

public class GetCommercesQueryValidator : AbstractValidator<GetCommercesQuery>
{
    private static readonly string[] Statuses = ["activo", "inactivo", "todos"];

    public GetCommercesQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");
        RuleFor(q => q.PageSize).GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
            .LessThanOrEqualTo(20).WithMessage("El valor máximo permitido para pageSize es 20.");
        RuleFor(q => q.Status)
            .Must(s => Statuses.Contains(s!.Trim().ToLowerInvariant()))
            .When(q => !string.IsNullOrWhiteSpace(q.Status))
            .WithMessage("El parámetro status solo puede ser activo, inactivo o todos.");
    }
}

public class GetCommercesQueryHandler(IApiCommerceRepository repository, IEnumerable<IValidator<GetCommercesQuery>> validators)
    : IRequestHandler<GetCommercesQuery, FeatureResult<PagedResultDto<CommerceListItemResponse>>>
{
    public async Task<FeatureResult<PagedResultDto<CommerceListItemResponse>>> Handle(GetCommercesQuery request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<GetCommercesQuery, PagedResultDto<CommerceListItemResponse>>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        bool? isActive = request.Status?.Trim().ToLowerInvariant() switch
        {
            "inactivo" => false,
            "todos" => null,
            _ => true // Sin status: solo activos
        };

        var page = await repository.GetPagedAsync(isActive, request.Page, request.PageSize);

        return FeatureResult<PagedResultDto<CommerceListItemResponse>>.Ok(new PagedResultDto<CommerceListItemResponse>
        {
            Page = page.Page,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords,
            Data = page.Data.Select(c => new CommerceListItemResponse
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Email = c.Email,
                PhoneNumber = c.PhoneNumber,
                Rnc = c.Rnc,
                IsActive = c.IsActive,
                HasAssociatedUser = c.UserId is not null,
                CreatedAt = c.CreatedAt
            }).ToList()
        });
    }
}
