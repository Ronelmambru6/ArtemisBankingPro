using ArtemisBankingPro.Core.Application.Dtos.Cashier;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class CashierRepository(ApplicationContext context) : ICashierRepository
{
    private const string DepositOrigin = "DEPÓSITO";
    private const string WithdrawalBeneficiary = "RETIRO";

    public async Task<CashierIndicatorsDto> GetIndicatorsAsync(string cashierId, DateTime today)
    {
        var tomorrow = today.AddDays(1);

        // Solo operaciones aprobadas del cajero en el día. Cada operación cuenta una vez: todas generan un DÉBITO
        // (retiro, pagos, transferencia a terceros) salvo el depósito, que solo genera un CRÉDITO.
        var operations = context.Transactions.AsNoTracking().Where(t =>
            t.ResponsibleUserId == cashierId &&
            t.Status == TransactionStatus.Approved &&
            t.CreatedAt >= today && t.CreatedAt < tomorrow &&
            (t.Type == TransactionType.Debit || t.Operation == TransactionOperation.Deposit));

        return new CashierIndicatorsDto
        {
            TransactionsToday = await operations.CountAsync(),
            PaymentsToday = await operations.CountAsync(t =>
                t.Operation == TransactionOperation.CreditCardPayment || t.Operation == TransactionOperation.LoanPayment),
            DepositsToday = await operations.CountAsync(t => t.Operation == TransactionOperation.Deposit),
            WithdrawalsToday = await operations.CountAsync(t => t.Operation == TransactionOperation.Withdrawal)
        };
    }

    public Task<SavingsAccountDto?> GetActiveAccountByNumberAsync(string number) =>
        context.SavingsAccounts.AsNoTracking()
            .Where(a => a.Number == number && a.Status == SavingsAccountStatus.Active)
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

    public async Task<bool> DepositAsync(int accountId, decimal amount, string cashierId, DateTime now)
    {
        var account = await GetActiveTrackedAsync(accountId);
        if (account is null)
            return false;

        // Balance y movimiento se guardan en un único SaveChanges (atómico).
        account.Balance += amount;
        account.Transactions.Add(new Transaction
        {
            Amount = amount,
            Type = TransactionType.Credit,
            Status = TransactionStatus.Approved,
            Operation = TransactionOperation.Deposit,
            Origin = DepositOrigin,
            Beneficiary = account.Number,
            ResponsibleUserId = cashierId,
            CreatedAt = now
        });

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<WithdrawalOutcome> WithdrawAsync(int accountId, decimal amount, string cashierId, DateTime now)
    {
        var account = await GetActiveTrackedAsync(accountId);
        if (account is null)
            return WithdrawalOutcome.AccountNotAvailable;

        if (account.Balance < amount)
        {
            account.Transactions.Add(BuildWithdrawal(account.Number, amount, TransactionStatus.Rejected, cashierId, now));
            await context.SaveChangesAsync();
            return WithdrawalOutcome.InsufficientFunds;
        }

        account.Balance -= amount;
        account.Transactions.Add(BuildWithdrawal(account.Number, amount, TransactionStatus.Approved, cashierId, now));
        await context.SaveChangesAsync();
        return WithdrawalOutcome.Approved;
    }

    public async Task RegisterRejectedWithdrawalAsync(int accountId, decimal amount, string cashierId, DateTime now)
    {
        var account = await GetActiveTrackedAsync(accountId);
        if (account is null)
            return;

        account.Transactions.Add(BuildWithdrawal(account.Number, amount, TransactionStatus.Rejected, cashierId, now));
        await context.SaveChangesAsync();
    }

    private Task<SavingsAccount?> GetActiveTrackedAsync(int accountId) =>
        context.SavingsAccounts.FirstOrDefaultAsync(a => a.Id == accountId && a.Status == SavingsAccountStatus.Active);

    private static Transaction BuildWithdrawal(string accountNumber, decimal amount, TransactionStatus status, string cashierId, DateTime now) => new()
    {
        Amount = amount,
        Type = TransactionType.Debit,
        Status = status,
        Operation = TransactionOperation.Withdrawal,
        Origin = accountNumber,
        Beneficiary = WithdrawalBeneficiary,
        ResponsibleUserId = cashierId,
        CreatedAt = now
    };
}
