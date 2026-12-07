using ArtemisBankingPro.Core.Application.Dtos.CashAdvance;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class CashAdvanceRepository(ApplicationContext context) : ICashAdvanceRepository
{
    public async Task<IReadOnlyList<CashAdvanceCardDto>> GetActiveCardsAsync(string userId) =>
        await context.CreditCards.AsNoTracking()
            .Where(c => c.UserId == userId && c.Status == CreditCardStatus.Active)
            .OrderBy(c => c.CreatedAt)
            .Select(ToCardDto)
            .ToListAsync();

    public async Task<IReadOnlyList<CashAdvanceAccountDto>> GetActiveAccountsAsync(string userId) =>
        await context.SavingsAccounts.AsNoTracking()
            .Where(a => a.UserId == userId && a.Status == SavingsAccountStatus.Active)
            .OrderByDescending(a => a.Type == AccountType.Principal).ThenByDescending(a => a.Balance)
            .Select(a => new CashAdvanceAccountDto
            {
                Id = a.Id, Number = a.Number, UserId = a.UserId, Balance = a.Balance, Status = a.Status
            })
            .ToListAsync();

    public Task<CashAdvanceCardDto?> GetCardAsync(int cardId) =>
        context.CreditCards.AsNoTracking().Where(c => c.Id == cardId).Select(ToCardDto).FirstOrDefaultAsync();

    public Task<CashAdvanceAccountDto?> GetAccountAsync(int accountId) =>
        context.SavingsAccounts.AsNoTracking().Where(a => a.Id == accountId)
            .Select(a => new CashAdvanceAccountDto
            {
                Id = a.Id, Number = a.Number, UserId = a.UserId, Balance = a.Balance, Status = a.Status
            })
            .FirstOrDefaultAsync();

    public async Task<CashAdvanceOutcome> ProcessAsync(
        int cardId, int accountId, decimal amount, decimal total, string userId, DateTime now)
    {
        var card = await context.CreditCards.FirstOrDefaultAsync(c =>
            c.Id == cardId && c.UserId == userId && c.Status == CreditCardStatus.Active);
        var account = await context.SavingsAccounts.FirstOrDefaultAsync(a =>
            a.Id == accountId && a.UserId == userId && a.Status == SavingsAccountStatus.Active);
        if (card is null || account is null)
            return CashAdvanceOutcome.NotAvailable;

        if (total > card.CreditLimit - card.Debt)
        {
            card.Consumptions.Add(BuildConsumption(total, ConsumptionStatus.Rejected, now));
            await context.SaveChangesAsync();
            return CashAdvanceOutcome.InsufficientCredit;
        }

        // Cuenta, deuda, CRÉDITO y consumo AVANCE se guardan en un único SaveChanges (atómico).
        account.Balance += amount;
        card.Debt += total;
        card.Consumptions.Add(BuildConsumption(total, ConsumptionStatus.Approved, now));
        account.Transactions.Add(new Transaction
        {
            Amount = amount,
            Type = TransactionType.Credit,
            Status = TransactionStatus.Approved,
            Operation = TransactionOperation.CashAdvance,
            Origin = card.LastFourDigits,
            Beneficiary = account.Number,
            ResponsibleUserId = userId,
            CreditCardId = card.Id,
            CreatedAt = now
        });

        await context.SaveChangesAsync();
        return CashAdvanceOutcome.Approved;
    }

    private static CardConsumption BuildConsumption(decimal total, ConsumptionStatus status, DateTime now) => new()
    {
        Amount = total,
        IsCashAdvance = true,
        Status = status,
        CreatedAt = now
    };

    private static readonly System.Linq.Expressions.Expression<Func<CreditCard, CashAdvanceCardDto>> ToCardDto = c => new()
    {
        Id = c.Id, Number = c.Number, UserId = c.UserId, CreditLimit = c.CreditLimit, Debt = c.Debt,
        ExpirationDate = c.ExpirationDate, Status = c.Status
    };
}
