using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Loan;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class LoanManagementRepository(ApplicationContext context, IProductNumberGenerator numberGenerator)
    : ILoanManagementRepository
{
    public async Task<PagedResultDto<LoanListItemDto>> GetPagedAsync(
        string? userId, LoanStatus? status, bool activeFirst, int page, int pageSize, DateTime today)
    {
        var query = context.Loans.AsNoTracking();

        if (userId is not null) query = query.Where(l => l.UserId == userId);
        if (status is not null) query = query.Where(l => l.Status == status);

        var total = await query.CountAsync();

        var ordered = activeFirst
            ? query.OrderBy(l => l.Status == LoanStatus.Active ? 0 : 1).ThenByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
            : query.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id);

        var data = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToListItem(today))
            .ToListAsync();

        return new PagedResultDto<LoanListItemDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalRecords = total,
            Data = data
        };
    }

    public Task<bool> UserHasLoansAsync(string userId) =>
        context.Loans.AnyAsync(l => l.UserId == userId);

    public Task<LoanListItemDto?> GetByIdAsync(int id, DateTime today) =>
        context.Loans.AsNoTracking()
            .Where(l => l.Id == id)
            .Select(ToListItem(today))
            .FirstOrDefaultAsync();

    public async Task<IReadOnlyList<LoanInstallmentDto>> GetInstallmentsAsync(int loanId) =>
        await context.LoanInstallments.AsNoTracking()
            .Where(i => i.LoanId == loanId)
            .OrderBy(i => i.Number)
            .Select(i => new LoanInstallmentDto
            {
                Id = i.Id,
                Number = i.Number,
                DueDate = i.DueDate,
                Amount = i.Amount,
                InterestAmount = i.InterestAmount,
                PrincipalAmount = i.PrincipalAmount,
                PendingBalance = i.PendingBalance,
                Status = i.Status,
                IsLate = i.IsLate
            })
            .ToListAsync();

    public async Task<IReadOnlySet<string>> GetClientIdsWithActiveLoanAsync(IReadOnlyCollection<string> clientIds)
    {
        var ids = await context.Loans.AsNoTracking()
            .Where(l => l.Status == LoanStatus.Active && clientIds.Contains(l.UserId))
            .Select(l => l.UserId)
            .Distinct()
            .ToListAsync();

        return ids.ToHashSet();
    }

    public Task<bool> HasActiveLoanAsync(string userId) =>
        context.Loans.AnyAsync(l => l.UserId == userId && l.Status == LoanStatus.Active);

    public async Task<LoanCreatedDto?> CreateWithDisbursementAsync(NewLoanDto data)
    {
        var account = await context.SavingsAccounts.FirstOrDefaultAsync(a =>
            a.UserId == data.ClientId &&
            a.Type == AccountType.Principal &&
            a.Status == SavingsAccountStatus.Active);

        if (account is null)
            return null;

        var loan = new Loan
        {
            Number = await numberGenerator.GenerateAsync(),
            UserId = data.ClientId,
            Amount = data.Amount,
            TermInMonths = data.TermInMonths,
            AnnualInterestRate = data.AnnualInterestRate,
            Status = LoanStatus.Active,
            AssignedByUserId = data.AdminId,
            CreatedAt = data.CreatedAt
        };

        foreach (var row in data.Schedule)
        {
            loan.Installments.Add(new LoanInstallment
            {
                Number = row.Number,
                DueDate = row.DueDate,
                Amount = row.Amount,
                InterestAmount = row.InterestAmount,
                PrincipalAmount = row.PrincipalAmount,
                PendingBalance = row.Amount,
                Status = InstallmentStatus.Pending,
                IsLate = false
            });
        }

        // Desembolso: balance + CRÉDITO cuyo origen es el préstamo. Todo se guarda en un único SaveChanges (atómico).
        account.Balance += data.Amount;
        account.Transactions.Add(new Transaction
        {
            Amount = data.Amount,
            Type = TransactionType.Credit,
            Status = TransactionStatus.Approved,
            Operation = TransactionOperation.LoanDisbursement,
            Origin = loan.Number,
            Beneficiary = account.Number,
            ResponsibleUserId = data.AdminId,
            Loan = loan
        });

        context.Loans.Add(loan);
        await context.SaveChangesAsync();

        return new LoanCreatedDto { Number = loan.Number };
    }

    public async Task<IReadOnlyList<LoanInstallmentDto>> GetFuturePendingInstallmentsAsync(int loanId, DateTime today) =>
        await context.LoanInstallments.AsNoTracking()
            .Where(i => i.LoanId == loanId && i.Status == InstallmentStatus.Pending && i.DueDate > today)
            .OrderBy(i => i.Number)
            .Select(i => new LoanInstallmentDto
            {
                Id = i.Id,
                Number = i.Number,
                DueDate = i.DueDate,
                Amount = i.Amount,
                InterestAmount = i.InterestAmount,
                PrincipalAmount = i.PrincipalAmount,
                PendingBalance = i.PendingBalance,
                Status = i.Status,
                IsLate = i.IsLate
            })
            .ToListAsync();

    public async Task ApplyRateChangeAsync(int loanId, decimal newRate, IReadOnlyList<InstallmentRecalcDto> installments)
    {
        var loan = await context.Loans.FirstAsync(l => l.Id == loanId);
        loan.AnnualInterestRate = newRate;

        var ids = installments.Select(i => i.Id).ToList();
        var entities = await context.LoanInstallments.Where(i => i.LoanId == loanId && ids.Contains(i.Id)).ToListAsync();

        foreach (var entity in entities)
        {
            var update = installments.First(i => i.Id == entity.Id);
            entity.Amount = update.Amount;
            entity.InterestAmount = update.InterestAmount;
            entity.PrincipalAmount = update.PrincipalAmount;
            entity.PendingBalance = update.Amount;
        }

        await context.SaveChangesAsync();
    }

    /// <summary>Proyección común del listado y del detalle. En mora = alguna cuota vencida sin pagar por completo.</summary>
    private static System.Linq.Expressions.Expression<Func<Loan, LoanListItemDto>> ToListItem(DateTime today) =>
        l => new LoanListItemDto
        {
            Id = l.Id,
            Number = l.Number,
            UserId = l.UserId,
            Amount = l.Amount,
            TermInMonths = l.TermInMonths,
            AnnualInterestRate = l.AnnualInterestRate,
            Status = l.Status,
            CreatedAt = l.CreatedAt,
            TotalInstallments = l.Installments.Count(),
            PaidInstallments = l.Installments.Count(i => i.Status == InstallmentStatus.Paid),
            PendingAmount = l.Installments.Sum(i => (decimal?)i.PendingBalance) ?? 0m,
            IsInArrears = l.Installments.Any(i =>
                i.Status != InstallmentStatus.Paid && (i.IsLate || i.DueDate < today))
        };
}
