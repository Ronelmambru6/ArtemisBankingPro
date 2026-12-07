using ArtemisBankingPro.Core.Application.Dtos.Api;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.SavingsAccounts.Queries;

/// <summary>GET /api/savings-account</summary>
public record GetSavingsAccountsQuery(
    int Page = 1, int PageSize = 20, string? Identification = null, string? Status = null, string? Type = null)
    : IRequest<PagedResultDto<SavingsAccountApiDto>>;

public class GetSavingsAccountsQueryValidator : AbstractValidator<GetSavingsAccountsQuery>
{
    private static readonly string[] AllowedStatus = ["activa", "cancelada", "todas"];
    private static readonly string[] AllowedTypes = ["principal", "secundaria", "todas"];

    public GetSavingsAccountsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");
        RuleFor(x => x.PageSize).GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
            .LessThanOrEqualTo(20).WithMessage("El valor máximo permitido para pageSize es 20.");
        RuleFor(x => x.Status)
            .Must(s => s is null || AllowedStatus.Contains(s.Trim().ToLowerInvariant()))
            .WithMessage("El parámetro status solo puede tener los valores activa, cancelada o todas.");
        RuleFor(x => x.Type)
            .Must(t => t is null || AllowedTypes.Contains(t.Trim().ToLowerInvariant()))
            .WithMessage("El parámetro type solo puede tener los valores principal, secundaria o todas.");
    }
}

public class GetSavingsAccountsQueryHandler(IAdminSavingsAccountService service, IUserService userService, IMapper mapper)
    : IRequestHandler<GetSavingsAccountsQuery, PagedResultDto<SavingsAccountApiDto>>
{
    public async Task<PagedResultDto<SavingsAccountApiDto>> Handle(GetSavingsAccountsQuery request, CancellationToken cancellationToken)
    {
        var search = new SavingsAccountSearchDto
        {
            Identification = request.Identification,
            Status = request.Status?.Trim().ToLowerInvariant() switch
            {
                "activa" => "Activas",
                "cancelada" => "Canceladas",
                "todas" => "Todas",
                _ => null
            },
            Type = request.Type?.Trim().ToLowerInvariant() switch
            {
                "principal" => "Principal",
                "secundaria" => "Secundaria",
                _ => null
            }
        };

        var result = await service.SearchAsync(search, request.Page, request.PageSize);

        // Una cédula sin cliente o sin cuentas devuelve un listado vacío (el API no responde 404 en el listado).
        if (!result.Success)
            return new PagedResultDto<SavingsAccountApiDto> { Page = request.Page, PageSize = request.PageSize };

        var page = result.Data!.MapPage<SavingsAccountDto, SavingsAccountApiDto>(mapper);

        // La cédula se obtiene del propietario de cada cuenta (Identity).
        var identifications = new Dictionary<string, string>();
        foreach (var clientId in page.Data.Select(a => a.ClientId).Distinct())
        {
            var user = await userService.GetByIdAsync(clientId);
            if (user is not null)
                identifications[clientId] = user.Identification;
        }

        foreach (var account in page.Data)
            account.Identification = identifications.GetValueOrDefault(account.ClientId);

        return page;
    }
}
