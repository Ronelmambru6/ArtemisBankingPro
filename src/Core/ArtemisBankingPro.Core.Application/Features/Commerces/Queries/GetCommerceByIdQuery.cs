using ArtemisBankingPro.Core.Application.Dtos.Commerces;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Commerces.Queries;

/// <summary>GET /api/commerce/{id} — detalle con su usuario asociado.</summary>
public record GetCommerceByIdQuery(int Id) : IRequest<FeatureResult<CommerceDetailResponse>>;

public class GetCommerceByIdQueryHandler(IApiCommerceRepository repository, IUserService userService)
    : IRequestHandler<GetCommerceByIdQuery, FeatureResult<CommerceDetailResponse>>
{
    public async Task<FeatureResult<CommerceDetailResponse>> Handle(GetCommerceByIdQuery request, CancellationToken cancellationToken)
    {
        var commerce = await repository.GetByIdAsync(request.Id);
        if (commerce is null)
            return FeatureResult<CommerceDetailResponse>.Fail(FeatureErrorType.NotFound, "El comercio indicado no existe.");

        var user = commerce.UserId is null ? null : await userService.GetByIdAsync(commerce.UserId);

        return FeatureResult<CommerceDetailResponse>.Ok(new CommerceDetailResponse
        {
            Id = commerce.Id,
            Name = commerce.Name,
            Description = commerce.Description,
            Email = commerce.Email,
            PhoneNumber = commerce.PhoneNumber,
            Rnc = commerce.Rnc,
            IsActive = commerce.IsActive,
            CreatedAt = commerce.CreatedAt,
            AssociatedUser = user is null ? null : new CommerceAssociatedUserResponse
            {
                Id = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                IsActive = user.IsActive
            }
        });
    }
}
