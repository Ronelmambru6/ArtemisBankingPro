using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class SavingsAccountManagementRepository(ApplicationContext context, IProductNumberGenerator numberGenerator)
    : ISavingsAccountManagementRepository
{
    public async Task<PagedResultDto<SavingsAccountDto>> GetPagedAsync(
        string? userId, SavingsAccountStatus? status, AccountType? type, int page, int pageSize)
    {
        var query = context.SavingsAccounts.AsNoTracking();

        if (userId is not null) query = query.Where(a => a.UserId == userId);
        if (status is not null) query = query.Where(a => a.Status == status);
        if (type is not null) query = query.Where(a => a.Type == type);

        var total = await query.CountAsync();

        // Activas primero; dentro de cada grupo, de la más reciente a la más antigua.
        var data = await query
            .OrderBy(a => a.Status == SavingsAccountStatus.Active ? 0 : 1)
            .ThenByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new SavingsAccountDto
            {
                Id = a.Id,
                Number = a.Number,
                UserId = a.UserId,
                Balance = a.Balance,
                Type = a.Type,
                Status = a.Status,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        return new PagedResultDto<SavingsAccountDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalRecords = total,
            Data = data
        };
    }

    public Task<bool> UserHasAccountsAsync(string userId) =>
        context.SavingsAccounts.AnyAsync(a => a.UserId == userId);

    public Task<bool> HasActivePrincipalAsync(string userId) =>
        context.SavingsAccounts.AnyAsync(a =>
            a.UserId == userId && a.Type == AccountType.Principal && a.Status == SavingsAccountStatus.Active);

    public Task<SavingsAccountDto?> GetByIdAsync(int id) =>
        context.SavingsAccounts.AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new SavingsAccountDto
            {
                Id = a.Id,
                Number = a.Number,
                UserId = a.UserId,
                Balance = a.Balance,
                Type = a.Type,
                Status = a.Status,
                CreatedAt = a.CreatedAt
            })
            .FirstOrDefaultAsync();

    public async Task<IReadOnlyList<AccountTransactionDto>> GetTransactionsAsync(int accountId) =>
        await context.Transactions.AsNoTracking()
            .Where(t => t.SavingsAccountId == accountId)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .Select(t => new AccountTransactionDto
            {
                Id = t.Id,
                CreatedAt = t.CreatedAt,
                Amount = t.Amount,
                Type = t.Type,
                Beneficiary = t.Beneficiary,
                Origin = t.Origin,
                Status = t.Status
            })
            .ToListAsync();

    public Task<SavingsAccountDto?> GetByNumberAsync(string number) =>
        context.SavingsAccounts.AsNoTracking()
            .Where(a => a.Number == number)
            .Select(a => new SavingsAccountDto
            {
                Id = a.Id,
                Number = a.Number,
                UserId = a.UserId,
                Balance = a.Balance,
                Type = a.Type,
                Status = a.Status,
                CreatedAt = a.CreatedAt
            })
            .FirstOrDefaultAsync();

    public async Task<PagedResultDto<AccountTransactionDto>> GetTransactionsPagedAsync(int accountId, int page, int pageSize)
    {
        var query = context.Transactions.AsNoTracking().Where(t => t.SavingsAccountId == accountId);

        var total = await query.CountAsync();
        var data = await query
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(t => new AccountTransactionDto
            {
                Id = t.Id,
                CreatedAt = t.CreatedAt,
                Amount = t.Amount,
                Type = t.Type,
                Beneficiary = t.Beneficiary,
                Origin = t.Origin,
                Status = t.Status
            })
            .ToListAsync();

        return new PagedResultDto<AccountTransactionDto> { Page = page, PageSize = pageSize, TotalRecords = total, Data = data };
    }

    public async Task<string> CreateSecondaryAsync(string userId, decimal initialBalance, string adminId)
    {
        var account = new SavingsAccount
        {
            Number = await numberGenerator.GenerateAsync(),
            UserId = userId,
            Balance = initialBalance,
            Type = AccountType.Secondary,
            Status = SavingsAccountStatus.Active,
            AssignedByUserId = adminId
        };

        if (initialBalance > 0)
        {
            account.Transactions.Add(new Transaction
            {
                Amount = initialBalance,
                Type = TransactionType.Credit,
                Status = TransactionStatus.Approved,
                Operation = TransactionOperation.InitialBalance,
                Origin = "APERTURA DE CUENTA",
                Beneficiary = account.Number,
                ResponsibleUserId = adminId
            });
        }

        context.SavingsAccounts.Add(account);
        await context.SaveChangesAsync();
        return account.Number;
    }

    public async Task CancelSecondaryAsync(int accountId, string adminId)
    {
        var account = await context.SavingsAccounts.FirstAsync(a => a.Id == accountId);
        var principal = await context.SavingsAccounts.FirstAsync(a =>
            a.UserId == account.UserId && a.Type == AccountType.Principal && a.Status == SavingsAccountStatus.Active);

        // Primero se transfiere el balance; luego se cancela. Todo se guarda en un único SaveChanges (atómico).
        if (account.Balance > 0)
        {
            var amount = account.Balance;

            account.Balance = 0;
            account.Transactions.Add(new Transaction
            {
                Amount = amount,
                Type = TransactionType.Debit,
                Status = TransactionStatus.Approved,
                Operation = TransactionOperation.AccountCancellation,
                Origin = account.Number,
                Beneficiary = principal.Number,
                ResponsibleUserId = adminId
            });

            principal.Balance += amount;
            principal.Transactions.Add(new Transaction
            {
                Amount = amount,
                Type = TransactionType.Credit,
                Status = TransactionStatus.Approved,
                Operation = TransactionOperation.AccountCancellation,
                Origin = account.Number,
                Beneficiary = principal.Number,
                ResponsibleUserId = adminId
            });
        }

        account.Status = SavingsAccountStatus.Cancelled;
        await context.SaveChangesAsync();
    }

    public async Task<IReadOnlyDictionary<string, decimal>> GetDebtByClientAsync(IReadOnlyCollection<string> clientIds)
    {
        var loans = await context.LoanInstallments.AsNoTracking()
            .Where(i => i.Loan.Status == LoanStatus.Active && clientIds.Contains(i.Loan.UserId))
            .GroupBy(i => i.Loan.UserId)
            .Select(g => new { UserId = g.Key, Amount = g.Sum(i => i.PendingBalance) })
            .ToListAsync();

        var cards = await context.CreditCards.AsNoTracking()
            .Where(c => c.Status == CreditCardStatus.Active && clientIds.Contains(c.UserId))
            .GroupBy(c => c.UserId)
            .Select(g => new { UserId = g.Key, Amount = g.Sum(c => c.Debt) })
            .ToListAsync();

        return loans.Concat(cards)
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
    }
}
