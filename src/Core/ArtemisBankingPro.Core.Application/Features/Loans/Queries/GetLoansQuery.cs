using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Loans;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Loans.Queries;

/// <summary>GET /api/loan — por defecto activos; con cédula y sin estado: todos (activos primero).</summary>
public record GetLoansQuery(int Page = 1, int PageSize = 20, string? Status = null, string? Identification = null)
    : IRequest<FeatureResult<PagedResultDto<LoanListItemResponse>>>;

public class GetLoansQueryValidator : AbstractValidator<GetLoansQuery>
{
    private static readonly string[] Statuses = ["activos", "completados", "todos"];

    public GetLoansQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");
        RuleFor(q => q.PageSize).GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
            .LessThanOrEqualTo(20).WithMessage("El valor máximo permitido para pageSize es 20.");
        RuleFor(q => q.Status)
            .Must(s => Statuses.Contains(s!.Trim().ToLowerInvariant()))
            .When(q => !string.IsNullOrWhiteSpace(q.Status))
            .WithMessage("El parámetro status solo puede ser activos, completados o todos.");
    }
}

public class GetLoansQueryHandler(
    ILoanManagementRepository repository,
    IUserService userService,
    IEnumerable<IValidator<GetLoansQuery>> validators)
    : IRequestHandler<GetLoansQuery, FeatureResult<PagedResultDto<LoanListItemResponse>>>
{
    public async Task<FeatureResult<PagedResultDto<LoanListItemResponse>>> Handle(GetLoansQuery request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<GetLoansQuery, PagedResultDto<LoanListItemResponse>>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        string? userId = null;
        var byIdentification = !string.IsNullOrWhiteSpace(request.Identification);
        if (byIdentification)
        {
            var client = await userService.GetClientByIdentificationAsync(request.Identification!.Trim());
            if (client is null)
                return FeatureResult<PagedResultDto<LoanListItemResponse>>.Ok(new PagedResultDto<LoanListItemResponse>
                {
                    Page = request.Page, PageSize = request.PageSize, TotalRecords = 0, Data = []
                });
            userId = client.Id;
        }

        LoanStatus? status = request.Status?.Trim().ToLowerInvariant() switch
        {
            "activos" => LoanStatus.Active,
            "completados" => LoanStatus.Completed,
            "todos" => null,
            _ => byIdentification ? null : LoanStatus.Active
        };

        var page = await repository.GetPagedAsync(userId, status, request.Page, request.PageSize, DateTime.Today);
        var names = await userService.GetFullNamesAsync(page.Data.Select(l => l.UserId).Distinct().ToList());

        return FeatureResult<PagedResultDto<LoanListItemResponse>>.Ok(new PagedResultDto<LoanListItemResponse>
        {
            Page = page.Page,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords,
            Data = page.Data.Select(l => LoanFeatureHelpers.ToListItem(l, names.GetValueOrDefault(l.UserId) ?? "—")).ToList()
        });
    }
}
