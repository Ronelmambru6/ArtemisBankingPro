using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Users.Queries;

/// <summary>GET /api/users/{id} — detalle con su cuenta principal (si tiene).</summary>
public record GetUserByIdQuery(string Id) : IRequest<FeatureResult<UserDetailResponse>>;

public class GetUserByIdQueryHandler(IUserService userService, IPrincipalAccountRepository accountRepository)
    : IRequestHandler<GetUserByIdQuery, FeatureResult<UserDetailResponse>>
{
    public async Task<FeatureResult<UserDetailResponse>> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await userService.GetByIdAsync(request.Id);
        if (user is null)
            return FeatureResult<UserDetailResponse>.Fail(FeatureErrorType.NotFound, "El usuario indicado no existe.");

        var account = await accountRepository.GetPrincipalAccountAsync(user.Id);

        return FeatureResult<UserDetailResponse>.Ok(new UserDetailResponse
        {
            Id = user.Id,
            UserName = user.UserName,
            Identification = user.Identification,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            MainAccount = account is null ? null : new MainAccountResponse
            {
                AccountNumber = account.Number,
                Balance = account.Balance,
                IsPrincipal = account.Type == AccountType.Principal,
                Status = account.Status.ToLabel()
            }
        });
    }
}
