using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Users.Queries;

/// <summary>GET /api/users/commerce — solo usuarios con rol Comercio, con su comercio.</summary>
public record GetCommerceUsersQuery(int Page = 1, int PageSize = 20)
    : IRequest<FeatureResult<PagedResultDto<CommerceUserResponse>>>;

public class GetCommerceUsersQueryValidator : AbstractValidator<GetCommerceUsersQuery>
{
    public GetCommerceUsersQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");
        RuleFor(q => q.PageSize).GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
            .LessThanOrEqualTo(20).WithMessage("El valor máximo permitido para pageSize es 20.");
    }
}

public class GetCommerceUsersQueryHandler(
    IUserService userService,
    ICommerceUserRepository commerceRepository,
    IEnumerable<IValidator<GetCommerceUsersQuery>> validators)
    : IRequestHandler<GetCommerceUsersQuery, FeatureResult<PagedResultDto<CommerceUserResponse>>>
{
    public async Task<FeatureResult<PagedResultDto<CommerceUserResponse>>> Handle(GetCommerceUsersQuery request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<GetCommerceUsersQuery, PagedResultDto<CommerceUserResponse>>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        var users = await userService.GetCommerceUsersAsync(request.Page, request.PageSize);
        var commerces = await commerceRepository.GetByUserIdsAsync(users.Data.Select(u => u.Id).ToList());

        return FeatureResult<PagedResultDto<CommerceUserResponse>>.Ok(new PagedResultDto<CommerceUserResponse>
        {
            Page = users.Page,
            PageSize = users.PageSize,
            TotalRecords = users.TotalRecords,
            Data = users.Data.Select(u =>
            {
                var commerce = commerces.GetValueOrDefault(u.Id);
                return new CommerceUserResponse
                {
                    Id = u.Id,
                    UserName = u.UserName,
                    Identification = u.Identification,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email,
                    Role = u.Role,
                    CommerceId = commerce?.Id,
                    CommerceName = commerce?.Name,
                    IsActive = u.IsActive
                };
            }).ToList()
        });
    }
}
