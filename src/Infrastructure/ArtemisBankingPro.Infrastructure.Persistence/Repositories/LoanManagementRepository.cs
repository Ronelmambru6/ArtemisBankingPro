using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Loans;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class LoanManagementRepository(ApplicationContext context, IProductNumberGenerator numberGenerator)
    : ILoanManagementRepository
{
    private IQueryable<LoanSummaryDto> Summaries(DateTime today) =>
        context.Loans.AsNoTracking().Select(l => new LoanSummaryDto
        {
            Id = l.Id,
            Number = l.Number,
            UserId = l.UserId,
            Amount = l.Amount,
            TotalInstallments = l.Installments.Count(),
            PaidInstallments = l.Installments.Count(i => i.Status == InstallmentStatus.Paid),
            PendingAmount = l.Installments.Sum(i => i.PendingBalance),
            AnnualInterestRate = l.AnnualInterestRate,
            TermInMonths = l.TermInMonths,
            Status = l.Status,
            IsLate = l.Installments.Any(i => i.DueDate < today && i.Status != InstallmentStatus.Paid),
            // Cuota vigente: la próxima pendiente; si no hay, la primera.
            MonthlyInstallment = l.Installments
                .OrderBy(i => i.Status == InstallmentStatus.Paid ? 1 : 0).ThenBy(i => i.Number)
                .Select(i => i.Amount).FirstOrDefault(),
            CreatedAt = l.CreatedAt
        });

    public async Task<PagedResultDto<LoanSummaryDto>> GetPagedAsync(string? userId, LoanStatus? status, int page, int pageSize, DateTime today)
    {
        var query = Summaries(today);
        if (userId is not null) query = query.Where(l => l.UserId == userId);
        if (status is not null) query = query.Where(l => l.Status == status);

        var total = await query.CountAsync();
        var data = await query
            .OrderBy(l => l.Status == LoanStatus.Active ? 0 : 1)
            .ThenByDescending(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultDto<LoanSummaryDto> { Page = page, PageSize = pageSize, TotalRecords = total, Data = data };
    }

    public Task<LoanSummaryDto?> GetSummaryAsync(int id, DateTime today) =>
        Summaries(today).FirstOrDefaultAsync(l => l.Id == id);

    public async Task<IReadOnlyList<LoanInstallmentDetailDto>> GetInstallmentsAsync(int loanId, DateTime today) =>
        await context.LoanInstallments.AsNoTracking()
            .Where(i => i.LoanId == loanId)
            .OrderBy(i => i.Number)
            .Select(i => new LoanInstallmentDetailDto
            {
                Number = i.Number,
                DueDate = i.DueDate,
                Amount = i.Amount,
                InterestAmount = i.InterestAmount,
                PrincipalAmount = i.PrincipalAmount,
                PendingBalance = i.PendingBalance,
                Status = i.Status,
                IsLate = i.DueDate < today && i.Status != InstallmentStatus.Paid
            })
            .ToListAsync();

    public Task<bool> HasActiveLoanAsync(string userId) =>
        context.Loans.AnyAsync(l => l.UserId == userId && l.Status == LoanStatus.Active);

    public Task<bool> HasActivePrincipalAccountAsync(string userId) =>
        context.SavingsAccounts.AnyAsync(a =>
            a.UserId == userId && a.Type == AccountType.Principal && a.Status == SavingsAccountStatus.Active);

    public async Task<CreatedLoanDto> CreateAsync(NewLoanDto request)
    {
        var principal = await context.SavingsAccounts.FirstAsync(a =>
            a.UserId == request.UserId && a.Type == AccountType.Principal && a.Status == SavingsAccountStatus.Active);

        var now = DateTime.Now;
        var schedule = AmortizationCalculator.Build(request.Amount, request.AnnualInterestRate, request.TermInMonths, now);

        var loan = new Loan
        {
            Number = await numberGenerator.GenerateAsync(),
            UserId = request.UserId,
            Amount = request.Amount,
            TermInMonths = request.TermInMonths,
            AnnualInterestRate = request.AnnualInterestRate,
            Status = LoanStatus.Active,
            AssignedByUserId = request.AdminId,
            CreatedAt = now
        };

        foreach (var row in schedule)
        {
            loan.Installments.Add(new LoanInstallment
            {
                Number = row.Number,
                DueDate = row.DueDate,
                Amount = row.Amount,
                InterestAmount = row.Interest,
                PrincipalAmount = row.Principal,
                PendingBalance = row.Amount,
                Status = InstallmentStatus.Pending,
                IsLate = false
            });
        }

        // Desembolso: el capital aprobado entra a la cuenta principal como CRÉDITO con origen = préstamo.
        principal.Balance += request.Amount;
        principal.Transactions.Add(new Transaction
        {
            Amount = request.Amount,
            Type = TransactionType.Credit,
            Status = TransactionStatus.Approved,
            Operation = TransactionOperation.LoanDisbursement,
            Origin = loan.Number,
            Beneficiary = principal.Number,
            ResponsibleUserId = request.AdminId,
            Loan = loan
        });

        context.Loans.Add(loan);
        await context.SaveChangesAsync(); // Préstamo + cuotas + desembolso en una sola operación

        return new CreatedLoanDto(loan.Id, loan.Number, schedule[0].Amount, schedule.Sum(r => r.Amount), now);
    }

    public async Task<RateChangeResultDto> UpdateRateAsync(int id, decimal annualRate, DateTime today)
    {
        var loan = await context.Loans.Include(l => l.Installments).FirstOrDefaultAsync(l => l.Id == id);
        if (loan is null) return new RateChangeResultDto(RateChangeStatus.NotFound);
        if (loan.Status != LoanStatus.Active) return new RateChangeResultDto(RateChangeStatus.NotActive);

        // Solo cuotas pendientes (sin pagos parciales) con vencimiento posterior a hoy.
        var future = loan.Installments
            .Where(i => i.Status == InstallmentStatus.Pending && i.DueDate.Date > today.Date)
            .OrderBy(i => i.Number)
            .ToList();

        if (future.Count == 0) return new RateChangeResultDto(RateChangeStatus.NoFutureInstallments);

        var remainingCapital = future.Sum(i => i.PrincipalAmount);
        var rows = AmortizationCalculator.Build(remainingCapital, annualRate, future.Select(i => i.DueDate).ToList(), future[0].Number);

        for (var i = 0; i < future.Count; i++)
        {
            future[i].Amount = rows[i].Amount;
            future[i].InterestAmount = rows[i].Interest;
            future[i].PrincipalAmount = rows[i].Principal;
            future[i].PendingBalance = rows[i].Amount;
        }

        loan.AnnualInterestRate = annualRate;
        await context.SaveChangesAsync();

        return new RateChangeResultDto(RateChangeStatus.Ok, loan.Number, loan.UserId, future[0].Amount, future[0].DueDate);
    }
}
