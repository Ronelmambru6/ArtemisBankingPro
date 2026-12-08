using ArtemisBankingPro.Core.Application.Dtos.ClientTransactions;
using ArtemisBankingPro.Core.Application.Dtos.Payments;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class TransferRepository(ApplicationContext context) : ITransferRepository
{
    public Task<PaymentAccountDto?> GetOwnedActiveAccountAsync(int accountId, string userId) =>
        context.SavingsAccounts.AsNoTracking()
            .Where(a => a.Id == accountId && a.UserId == userId && a.Status == SavingsAccountStatus.Active)
            .Select(a => new PaymentAccountDto { Id = a.Id, Number = a.Number, UserId = a.UserId, Balance = a.Balance })
            .FirstOrDefaultAsync();

    public Task<string?> GetOwnedActiveCardNumberAsync(int cardId, string userId) =>
        context.CreditCards.AsNoTracking()
            .Where(c => c.Id == cardId && c.UserId == userId && c.Status == CreditCardStatus.Active)
            .Select(c => c.Number)
            .FirstOrDefaultAsync();

    public Task<string?> GetOwnedActiveLoanNumberAsync(int loanId, string userId) =>
        context.Loans.AsNoTracking()
            .Where(l => l.Id == loanId && l.UserId == userId && l.Status == LoanStatus.Active)
            .Select(l => l.Number)
            .FirstOrDefaultAsync();

    public async Task<IReadOnlyList<BeneficiaryAccountDto>> GetBeneficiariesAsync(string userId) =>
        await context.Beneficiaries.AsNoTracking()
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new BeneficiaryAccountDto
            {
                BeneficiaryId = b.Id,
                AccountId = b.SavingsAccountId,
                AccountNumber = b.SavingsAccount.Number,
                AccountUserId = b.SavingsAccount.UserId,
                AccountIsActive = b.SavingsAccount.Status == SavingsAccountStatus.Active
            })
            .ToListAsync();

    public Task<BeneficiaryAccountDto?> GetBeneficiaryAsync(int beneficiaryId, string userId) =>
        context.Beneficiaries.AsNoTracking()
            .Where(b => b.Id == beneficiaryId && b.UserId == userId)
            .Select(b => new BeneficiaryAccountDto
            {
                BeneficiaryId = b.Id,
                AccountId = b.SavingsAccountId,
                AccountNumber = b.SavingsAccount.Number,
                AccountUserId = b.SavingsAccount.UserId,
                AccountIsActive = b.SavingsAccount.Status == SavingsAccountStatus.Active
            })
            .FirstOrDefaultAsync();

    public async Task<bool> ApplyTransferAsync(int sourceAccountId, int destinationAccountId, decimal amount,
        TransactionOperation operation, string responsibleUserId)
    {
        var source = await context.SavingsAccounts.FirstAsync(a => a.Id == sourceAccountId);
        var destination = await context.SavingsAccounts.FirstAsync(a => a.Id == destinationAccountId);

        if (source.Status != SavingsAccountStatus.Active || destination.Status != SavingsAccountStatus.Active ||
            source.Balance < amount || amount <= 0)
            return false;

        source.Balance -= amount;
        destination.Balance += amount;

        source.Transactions.Add(new Transaction
        {
            Amount = amount,
            Type = TransactionType.Debit,
            Status = TransactionStatus.Approved,
            Operation = operation,
            Origin = source.Number,
            Beneficiary = destination.Number,
            ResponsibleUserId = responsibleUserId
        });

        destination.Transactions.Add(new Transaction
        {
            Amount = amount,
            Type = TransactionType.Credit,
            Status = TransactionStatus.Approved,
            Operation = operation,
            Origin = source.Number,
            Beneficiary = destination.Number,
            ResponsibleUserId = responsibleUserId
        });

        await context.SaveChangesAsync(); // Débito y crédito juntos: o se aplican ambos o ninguno
        return true;
    }
}
