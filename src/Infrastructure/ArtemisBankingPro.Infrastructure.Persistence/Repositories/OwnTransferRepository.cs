using ArtemisBankingPro.Core.Application.Dtos.OwnTransfer;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class OwnTransferRepository(ApplicationContext context) : IOwnTransferRepository
{
    public async Task<IReadOnlyList<OwnTransferAccountDto>> GetActiveAccountsAsync(string userId) =>
        await context.SavingsAccounts.AsNoTracking()
            .Where(a => a.UserId == userId && a.Status == SavingsAccountStatus.Active)
            .OrderByDescending(a => a.Type == AccountType.Principal).ThenByDescending(a => a.Balance)
            .Select(a => new OwnTransferAccountDto
            {
                Id = a.Id, Number = a.Number, UserId = a.UserId, Balance = a.Balance, Status = a.Status
            })
            .ToListAsync();

    public Task<OwnTransferAccountDto?> GetAccountAsync(int accountId) =>
        context.SavingsAccounts.AsNoTracking().Where(a => a.Id == accountId)
            .Select(a => new OwnTransferAccountDto
            {
                Id = a.Id, Number = a.Number, UserId = a.UserId, Balance = a.Balance, Status = a.Status
            })
            .FirstOrDefaultAsync();

    public async Task<OwnTransferOutcome> TransferAsync(int originId, int destinationId, decimal amount, string userId, DateTime now)
    {
        var accounts = await context.SavingsAccounts
            .Where(a => (a.Id == originId || a.Id == destinationId) && a.UserId == userId && a.Status == SavingsAccountStatus.Active)
            .ToListAsync();

        var origin = accounts.FirstOrDefault(a => a.Id == originId);
        var destination = accounts.FirstOrDefault(a => a.Id == destinationId);
        if (origin is null || destination is null)
            return OwnTransferOutcome.AccountNotAvailable;

        if (origin.Balance < amount)
        {
            origin.Transactions.Add(Build(origin.Number, destination.Number, amount, TransactionType.Debit, TransactionStatus.Rejected, userId, now));
            await context.SaveChangesAsync();
            return OwnTransferOutcome.InsufficientFunds;
        }

        // Ambos balances y ambos movimientos se guardan en un único SaveChanges (una sola transacción de base de datos).
        origin.Balance -= amount;
        destination.Balance += amount;
        origin.Transactions.Add(Build(origin.Number, destination.Number, amount, TransactionType.Debit, TransactionStatus.Approved, userId, now));
        destination.Transactions.Add(Build(origin.Number, destination.Number, amount, TransactionType.Credit, TransactionStatus.Approved, userId, now));

        await context.SaveChangesAsync();
        return OwnTransferOutcome.Approved;
    }

    public async Task RegisterRejectedAsync(int originId, string destinationNumber, decimal amount, string userId, DateTime now)
    {
        var origin = await context.SavingsAccounts
            .FirstOrDefaultAsync(a => a.Id == originId && a.UserId == userId && a.Status == SavingsAccountStatus.Active);
        if (origin is null)
            return;

        origin.Transactions.Add(Build(origin.Number, destinationNumber, amount, TransactionType.Debit, TransactionStatus.Rejected, userId, now));
        await context.SaveChangesAsync();
    }

    private static Transaction Build(
        string originNumber, string destinationNumber, decimal amount, TransactionType type, TransactionStatus status,
        string userId, DateTime now) => new()
    {
        Amount = amount,
        Type = type,
        Status = status,
        Operation = TransactionOperation.OwnAccountsTransfer,
        Origin = originNumber,
        Beneficiary = destinationNumber,
        ResponsibleUserId = userId,
        CreatedAt = now
    };
}
