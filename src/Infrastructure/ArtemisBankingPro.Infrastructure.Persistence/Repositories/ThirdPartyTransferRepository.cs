using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class ThirdPartyTransferRepository(ApplicationContext context) : IThirdPartyTransferRepository
{
    public async Task<ThirdPartyTransferOutcome> TransferAsync(
        int originId, int destinationId, decimal amount, string cashierId, DateTime now)
    {
        var accounts = await context.SavingsAccounts
            .Where(a => (a.Id == originId || a.Id == destinationId) && a.Status == SavingsAccountStatus.Active)
            .ToListAsync();

        var origin = accounts.FirstOrDefault(a => a.Id == originId);
        var destination = accounts.FirstOrDefault(a => a.Id == destinationId);
        if (origin is null || destination is null)
            return ThirdPartyTransferOutcome.AccountNotAvailable;

        if (origin.Balance < amount)
        {
            origin.Transactions.Add(Build(origin.Number, destination.Number, amount, TransactionType.Debit, TransactionStatus.Rejected, cashierId, now));
            await context.SaveChangesAsync();
            return ThirdPartyTransferOutcome.InsufficientFunds;
        }

        // Ambos balances y ambos movimientos se guardan en un único SaveChanges (una sola transacción de base de datos).
        origin.Balance -= amount;
        destination.Balance += amount;
        origin.Transactions.Add(Build(origin.Number, destination.Number, amount, TransactionType.Debit, TransactionStatus.Approved, cashierId, now));
        destination.Transactions.Add(Build(origin.Number, destination.Number, amount, TransactionType.Credit, TransactionStatus.Approved, cashierId, now));

        await context.SaveChangesAsync();
        return ThirdPartyTransferOutcome.Approved;
    }

    public async Task RegisterRejectedAsync(int originId, string destinationNumber, decimal amount, string cashierId, DateTime now)
    {
        var origin = await context.SavingsAccounts
            .FirstOrDefaultAsync(a => a.Id == originId && a.Status == SavingsAccountStatus.Active);
        if (origin is null)
            return;

        origin.Transactions.Add(Build(origin.Number, destinationNumber, amount, TransactionType.Debit, TransactionStatus.Rejected, cashierId, now));
        await context.SaveChangesAsync();
    }

    private static Transaction Build(
        string originNumber, string destinationNumber, decimal amount, TransactionType type, TransactionStatus status,
        string cashierId, DateTime now) => new()
    {
        Amount = amount,
        Type = type,
        Status = status,
        Operation = TransactionOperation.ThirdPartyTransfer,
        Origin = originNumber,
        Beneficiary = destinationNumber,
        ResponsibleUserId = cashierId,
        CreatedAt = now
    };
}
