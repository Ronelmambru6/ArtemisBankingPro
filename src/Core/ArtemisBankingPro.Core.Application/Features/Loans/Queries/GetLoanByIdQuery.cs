using ArtemisBankingPro.Core.Application.Dtos.Loans;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Loans.Queries;

/// <summary>GET /api/loan/{id} — detalle y tabla de amortización.</summary>
public record GetLoanByIdQuery(string Id) : IRequest<FeatureResult<LoanDetailResponse>>;

public class GetLoanByIdQueryHandler(ILoanManagementRepository repository, IUserService userService)
    : IRequestHandler<GetLoanByIdQuery, FeatureResult<LoanDetailResponse>>
{
    public async Task<FeatureResult<LoanDetailResponse>> Handle(GetLoanByIdQuery request, CancellationToken cancellationToken)
    {
        var today = DateTime.Today;
        var loan = int.TryParse(request.Id, out var id) ? await repository.GetSummaryAsync(id, today) : null;
        if (loan is null)
            return FeatureResult<LoanDetailResponse>.Fail(FeatureErrorType.NotFound, "El préstamo indicado no existe.");

        var installments = await repository.GetInstallmentsAsync(loan.Id, today);
        var names = await userService.GetFullNamesAsync([loan.UserId]);

        return FeatureResult<LoanDetailResponse>.Ok(new LoanDetailResponse
        {
            Id = loan.Id.ToString(),
            LoanNumber = loan.Number,
            ClientId = loan.UserId,
            ClientFullName = names.GetValueOrDefault(loan.UserId) ?? "—",
            CapitalAmount = loan.Amount,
            AnnualInterestRate = loan.AnnualInterestRate,
            TermInMonths = loan.TermInMonths,
            MonthlyInstallment = loan.MonthlyInstallment,
            PendingAmount = loan.PendingAmount,
            Status = LoanFeatureHelpers.StatusLabel(loan.Status),
            ClientPaymentStatus = LoanFeatureHelpers.PaymentStatusLabel(loan.IsLate),
            CreatedAt = loan.CreatedAt,
            Amortization = installments.Select(i => new AmortizationRowResponse
            {
                InstallmentNumber = i.Number,
                DueDate = DateOnly.FromDateTime(i.DueDate),
                InstallmentAmount = i.Amount,
                InterestAmount = i.InterestAmount,
                CapitalAmount = i.PrincipalAmount,
                PendingInstallmentAmount = i.PendingBalance,
                PaymentStatus = i.Status.ToLabel(),
                IsLate = i.IsLate
            }).ToList()
        });
    }
}
