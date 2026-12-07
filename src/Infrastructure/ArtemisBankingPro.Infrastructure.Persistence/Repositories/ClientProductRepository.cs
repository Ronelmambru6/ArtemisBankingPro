using ArtemisBankingPro.Core.Application.Dtos.ClientProducts;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class ClientProductRepository(ApplicationContext context) : IClientProductRepository
{
    public async Task<IReadOnlyList<SavingsAccountDto>> GetActiveAccountsAsync(string userId) =>
        await context.SavingsAccounts.AsNoTracking()
            .Where(a => a.UserId == userId && a.Status == SavingsAccountStatus.Active)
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

    public async Task<IReadOnlyList<ClientLoanDto>> GetActiveLoansAsync(string userId, DateTime today) =>
        await context.Loans.AsNoTracking()
            .Where(l => l.UserId == userId && l.Status == LoanStatus.Active)
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new ClientLoanDto
            {
                Id = l.Id,
                Number = l.Number,
                Amount = l.Amount,
                AnnualInterestRate = l.AnnualInterestRate,
                TermInMonths = l.TermInMonths,
                TotalInstallments = l.Installments.Count(),
                PaidInstallments = l.Installments.Count(i => i.Status == InstallmentStatus.Paid),
                PendingAmount = l.Installments.Sum(i => i.PendingBalance),
                IsLate = l.Installments.Any(i => i.DueDate < today && i.Status != InstallmentStatus.Paid)
            })
            .ToListAsync();

    public async Task<IReadOnlyList<ClientCreditCardDto>> GetActiveCreditCardsAsync(string userId) =>
        await context.CreditCards.AsNoTracking()
            .Where(c => c.UserId == userId && c.Status == CreditCardStatus.Active)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new ClientCreditCardDto
            {
                Id = c.Id,
                Number = c.Number,
                CreditLimit = c.CreditLimit,
                ExpirationDate = c.ExpirationDate,
                Debt = c.Debt
            })
            .ToListAsync();

    public async Task<SavingsAccountDetailDto?> GetAccountDetailAsync(string userId, int accountId)
    {
        var account = await context.SavingsAccounts.AsNoTracking()
            .Where(a => a.Id == accountId && a.UserId == userId)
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

        if (account is null)
            return null;

        var transactions = await context.Transactions.AsNoTracking()
            .Where(t => t.SavingsAccountId == accountId)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .Select(t => new AccountTransactionDto
            {
                CreatedAt = t.CreatedAt,
                Amount = t.Amount,
                Type = t.Type,
                Beneficiary = t.Beneficiary,
                Origin = t.Origin,
                Status = t.Status
            })
            .ToListAsync();

        return new SavingsAccountDetailDto { Account = account, Transactions = transactions };
    }

    public async Task<ClientLoanDetailDto?> GetLoanDetailAsync(string userId, int loanId, DateTime today)
    {
        var loan = await context.Loans.AsNoTracking()
            .Where(l => l.Id == loanId && l.UserId == userId)
            .Select(l => new ClientLoanDto
            {
                Id = l.Id,
                Number = l.Number,
                Amount = l.Amount,
                AnnualInterestRate = l.AnnualInterestRate,
                TermInMonths = l.TermInMonths,
                TotalInstallments = l.Installments.Count(),
                PaidInstallments = l.Installments.Count(i => i.Status == InstallmentStatus.Paid),
                PendingAmount = l.Installments.Sum(i => i.PendingBalance),
                IsLate = l.Installments.Any(i => i.DueDate < today && i.Status != InstallmentStatus.Paid)
            })
            .FirstOrDefaultAsync();

        if (loan is null)
            return null;

        var installments = await context.LoanInstallments.AsNoTracking()
            .Where(i => i.LoanId == loanId)
            .OrderBy(i => i.Number)
            .Select(i => new LoanInstallmentDto
            {
                Number = i.Number,
                DueDate = i.DueDate,
                Amount = i.Amount,
                PendingBalance = i.PendingBalance,
                Status = i.Status,
                IsLate = i.DueDate < today && i.Status != InstallmentStatus.Paid
            })
            .ToListAsync();

        return new ClientLoanDetailDto { Loan = loan, Installments = installments };
    }

    public async Task<ClientCreditCardDetailDto?> GetCreditCardDetailAsync(string userId, int cardId)
    {
        var card = await context.CreditCards.AsNoTracking()
            .Where(c => c.Id == cardId && c.UserId == userId)
            .Select(c => new ClientCreditCardDto
            {
                Id = c.Id,
                Number = c.Number,
                CreditLimit = c.CreditLimit,
                ExpirationDate = c.ExpirationDate,
                Debt = c.Debt
            })
            .FirstOrDefaultAsync();

        if (card is null)
            return null;

        var consumptions = await context.CardConsumptions.AsNoTracking()
            .Where(c => c.CreditCardId == cardId)
            .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            .Select(c => new CardConsumptionDto
            {
                CreatedAt = c.CreatedAt,
                Amount = c.Amount,
                CommerceName = c.Commerce != null ? c.Commerce.Name : null,
                IsCashAdvance = c.IsCashAdvance,
                Status = c.Status
            })
            .ToListAsync();

        return new ClientCreditCardDetailDto { Card = card, Consumptions = consumptions };
    }
}
