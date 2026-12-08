using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.HermesPay;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class HermesPayRepository(ApplicationContext context) : IHermesPayRepository
{
    public Task<HermesCommerceDto?> GetCommerceByIdAsync(int commerceId) =>
        context.Commerces.AsNoTracking().Where(c => c.Id == commerceId).Select(ToCommerceDto).FirstOrDefaultAsync();

    public Task<HermesCommerceDto?> GetCommerceByUserIdAsync(string userId) =>
        context.Commerces.AsNoTracking().Where(c => c.UserId == userId).Select(ToCommerceDto).FirstOrDefaultAsync();

    public Task<HermesAccountDto?> GetActivePrincipalAccountAsync(string userId) =>
        context.SavingsAccounts.AsNoTracking()
            .Where(a => a.UserId == userId && a.Type == AccountType.Principal && a.Status == SavingsAccountStatus.Active)
            .Select(a => new HermesAccountDto { Id = a.Id, Number = a.Number, UserId = a.UserId })
            .FirstOrDefaultAsync();

    public Task<HermesCardDto?> GetCardByNumberAsync(string cardNumber) =>
        context.CreditCards.AsNoTracking().Where(c => c.Number == cardNumber)
            .Select(c => new HermesCardDto
            {
                Id = c.Id, Number = c.Number, CvcHash = c.CvcHash, UserId = c.UserId, CreditLimit = c.CreditLimit,
                Debt = c.Debt, ExpirationDate = c.ExpirationDate, Status = c.Status
            })
            .FirstOrDefaultAsync();

    public async Task<PagedResultDto<HermesTransactionDto>> GetReceivedPaymentsAsync(string commerceUserId, int page, int pageSize)
    {
        var query = context.Transactions.AsNoTracking()
            .Where(t => t.SavingsAccount.UserId == commerceUserId
                        && t.SavingsAccount.Type == AccountType.Principal
                        && t.Operation == TransactionOperation.CommercePayment
                        && t.Type == TransactionType.Credit);

        var total = await query.CountAsync();
        var data = await query
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(t => new HermesTransactionDto
            {
                Id = t.Id, CreatedAt = t.CreatedAt, Amount = t.Amount, Origin = t.Origin, Status = t.Status
            })
            .ToListAsync();

        return new PagedResultDto<HermesTransactionDto> { Page = page, PageSize = pageSize, TotalRecords = total, Data = data };
    }

    public async Task<HermesPaymentOutcome> ProcessPaymentAsync(
        int cardId, int commerceId, int accountId, decimal amount, string responsibleUserId, DateTime now)
    {
        var card = await context.CreditCards.FirstOrDefaultAsync(c => c.Id == cardId && c.Status == CreditCardStatus.Active);
        var account = await context.SavingsAccounts.FirstOrDefaultAsync(a => a.Id == accountId && a.Status == SavingsAccountStatus.Active);
        if (card is null || account is null)
            return HermesPaymentOutcome.NotAvailable;

        // Crédito disponible = límite - deuda; se revalida aquí dentro de la misma operación.
        if (amount > card.CreditLimit - card.Debt)
        {
            card.Consumptions.Add(BuildConsumption(commerceId, amount, ConsumptionStatus.Rejected, now));
            await context.SaveChangesAsync();
            return HermesPaymentOutcome.InsufficientCredit;
        }

        // Deuda, saldo, CRÉDITO y consumo APROBADO se guardan con un único SaveChanges (atómico).
        card.Debt += amount;
        account.Balance += amount;
        card.Consumptions.Add(BuildConsumption(commerceId, amount, ConsumptionStatus.Approved, now));
        account.Transactions.Add(new Transaction
        {
            Amount = amount,
            Type = TransactionType.Credit,
            Status = TransactionStatus.Approved,
            Operation = TransactionOperation.CommercePayment,
            Origin = card.LastFourDigits,
            Beneficiary = account.Number,
            ResponsibleUserId = responsibleUserId,
            CreditCardId = card.Id,
            CreatedAt = now
        });

        await context.SaveChangesAsync();
        return HermesPaymentOutcome.Approved;
    }

    private static CardConsumption BuildConsumption(int commerceId, decimal amount, ConsumptionStatus status, DateTime now) => new()
    {
        Amount = amount,
        CommerceId = commerceId,
        IsCashAdvance = false,
        Status = status,
        CreatedAt = now
    };

    private static readonly System.Linq.Expressions.Expression<Func<Commerce, HermesCommerceDto>> ToCommerceDto = c => new()
    {
        Id = c.Id, Name = c.Name, Email = c.Email, IsActive = c.IsActive, UserId = c.UserId
    };
}
