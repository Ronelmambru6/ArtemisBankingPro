using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Users.Queries;

/// <summary>GET /api/users — usuarios de la Web App (sin Comercio), del más reciente al más antiguo.</summary>
public record GetUsersQuery(int Page = 1, int PageSize = 20, string? Role = null)
    : IRequest<FeatureResult<PagedResultDto<UserResponse>>>;

public class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");
        RuleFor(q => q.PageSize).GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
            .LessThanOrEqualTo(20).WithMessage("El valor máximo permitido para pageSize es 20.");
        RuleFor(q => q.Role)
            .Must(r => UserFeatureHelpers.NormalizeWebRole(r) is not null)
            .When(q => !string.IsNullOrWhiteSpace(q.Role))
            .WithMessage("El parámetro role solo puede ser administrador, cajero o cliente.");
    }
}

public class GetUsersQueryHandler(IUserService userService, IEnumerable<IValidator<GetUsersQuery>> validators)
    : IRequestHandler<GetUsersQuery, FeatureResult<PagedResultDto<UserResponse>>>
{
    public async Task<FeatureResult<PagedResultDto<UserResponse>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<GetUsersQuery, PagedResultDto<UserResponse>>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        var result = await userService.GetWebUsersAsync(
            UserFeatureHelpers.NormalizeWebRole(request.Role), request.Page, request.PageSize);

        return FeatureResult<PagedResultDto<UserResponse>>.Ok(new PagedResultDto<UserResponse>
        {
            Page = result.Page,
            PageSize = result.PageSize,
            TotalRecords = result.TotalRecords,
            Data = result.Data.Select(UserFeatureHelpers.ToResponse).ToList()
        });
    }
}
