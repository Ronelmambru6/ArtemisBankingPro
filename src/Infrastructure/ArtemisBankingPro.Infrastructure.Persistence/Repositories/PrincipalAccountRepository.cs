using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class PrincipalAccountRepository(ApplicationContext context, IProductNumberGenerator numberGenerator)
    : IPrincipalAccountRepository
{
    public async Task<string> CreatePrincipalAccountAsync(string userId, decimal initialBalance, string adminId)
    {
        var account = new SavingsAccount
        {
            Number = await numberGenerator.GenerateAsync(),
            UserId = userId,
            Balance = initialBalance,
            Type = AccountType.Principal,
            Status = SavingsAccountStatus.Active,
            AssignedByUserId = adminId
        };

        // Balance asignado al momento de la apertura: CRÉDITO en el historial.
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

    public async Task<bool> AddToPrincipalAccountAsync(string userId, decimal amount, string adminId)
    {
        var account = await context.SavingsAccounts.FirstOrDefaultAsync(a =>
            a.UserId == userId &&
            a.Type == AccountType.Principal &&
            a.Status == SavingsAccountStatus.Active);

        if (account is null)
            return false;

        account.Balance += amount;
        account.Transactions.Add(new Transaction
        {
            Amount = amount,
            Type = TransactionType.Credit,
            Status = TransactionStatus.Approved,
            Operation = TransactionOperation.AdminAdjustment,
            Origin = "AJUSTE ADMINISTRATIVO",
            Beneficiary = account.Number,
            ResponsibleUserId = adminId
        });

        await context.SaveChangesAsync();
        return true;
    }

    public Task<SavingsAccountDto?> GetPrincipalAccountAsync(string userId) =>
        context.SavingsAccounts.AsNoTracking()
            .Where(a => a.UserId == userId && a.Type == AccountType.Principal)
            .OrderBy(a => a.Status == SavingsAccountStatus.Active ? 0 : 1)
            .ThenByDescending(a => a.CreatedAt)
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
}
