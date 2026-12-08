using ArtemisBankingPro.Core.Application.Dtos.Payments;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class PaymentRepository(ApplicationContext context) : IPaymentRepository
{
    public Task<PaymentAccountDto?> GetActiveAccountAsync(string number) =>
        context.SavingsAccounts.AsNoTracking()
            .Where(a => a.Number == number && a.Status == SavingsAccountStatus.Active)
            .Select(a => new PaymentAccountDto { Id = a.Id, Number = a.Number, UserId = a.UserId, Balance = a.Balance })
            .FirstOrDefaultAsync();

    public Task<PaymentCardDto?> GetActiveCardAsync(string number) =>
        context.CreditCards.AsNoTracking()
            .Where(c => c.Number == number && c.Status == CreditCardStatus.Active)
            .Select(c => new PaymentCardDto { Id = c.Id, Number = c.Number, UserId = c.UserId, Debt = c.Debt })
            .FirstOrDefaultAsync();

    public Task<PaymentLoanDto?> GetActiveLoanAsync(string number) =>
        context.Loans.AsNoTracking()
            .Where(l => l.Number == number && l.Status == LoanStatus.Active)
            .Select(l => new PaymentLoanDto
            {
                Id = l.Id,
                Number = l.Number,
                UserId = l.UserId,
                PendingAmount = l.Installments.Sum(i => i.PendingBalance),
                HasPendingInstallments = l.Installments.Any(i => i.Status != InstallmentStatus.Paid)
            })
            .FirstOrDefaultAsync();

    public async Task<bool> ApplyCardPaymentAsync(int accountId, int cardId, decimal amount, string responsibleUserId)
    {
        var account = await context.SavingsAccounts.FirstAsync(a => a.Id == accountId);
        var card = await context.CreditCards.FirstAsync(c => c.Id == cardId);

        if (account.Status != SavingsAccountStatus.Active || card.Status != CreditCardStatus.Active ||
            account.Balance < amount || card.Debt < amount)
            return false;

        account.Balance -= amount;
        card.Debt -= amount; // El crédito disponible (límite - deuda) se actualiza solo

        account.Transactions.Add(new Transaction
        {
            Amount = amount,
            Type = TransactionType.Debit,
            Status = TransactionStatus.Approved,
            Operation = TransactionOperation.CreditCardPayment,
            Origin = account.Number,
            Beneficiary = card.LastFourDigits,
            ResponsibleUserId = responsibleUserId,
            CreditCardId = card.Id
        });

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ApplyLoanPaymentAsync(int accountId, int loanId, decimal amount, string responsibleUserId)
    {
        var account = await context.SavingsAccounts.FirstAsync(a => a.Id == accountId);
        var loan = await context.Loans.Include(l => l.Installments).FirstAsync(l => l.Id == loanId);

        var pending = loan.Installments.Sum(i => i.PendingBalance);
        if (account.Status != SavingsAccountStatus.Active || loan.Status != LoanStatus.Active ||
            account.Balance < amount || pending < amount)
            return false;

        account.Balance -= amount;

        // Se aplica desde la cuota pendiente más antigua hacia las siguientes.
        var today = DateTime.Today;
        var remaining = amount;
        foreach (var installment in loan.Installments
                     .Where(i => i.Status != InstallmentStatus.Paid)
                     .OrderBy(i => i.DueDate).ThenBy(i => i.Number))
        {
            if (remaining <= 0)
                break;

            var applied = Math.Min(remaining, installment.PendingBalance);
            installment.PendingBalance -= applied;
            remaining -= applied;

            installment.Status = installment.PendingBalance == 0
                ? InstallmentStatus.Paid
                : InstallmentStatus.PartiallyPaid;

            // Una cuota pagada completamente deja de estar atrasada.
            installment.IsLate = installment.PendingBalance > 0 && installment.DueDate < today;
        }

        if (loan.Installments.All(i => i.Status == InstallmentStatus.Paid))
            loan.Status = LoanStatus.Completed;

        account.Transactions.Add(new Transaction
        {
            Amount = amount,
            Type = TransactionType.Debit,
            Status = TransactionStatus.Approved,
            Operation = TransactionOperation.LoanPayment,
            Origin = account.Number,
            Beneficiary = loan.Number,
            ResponsibleUserId = responsibleUserId,
            LoanId = loan.Id
        });

        await context.SaveChangesAsync(); // Todo en una sola operación atómica
        return true;
    }

    public async Task RegisterRejectedAsync(int accountId, decimal amount, string beneficiary,
        TransactionOperation operation, string responsibleUserId, int? creditCardId = null, int? loanId = null)
    {
        var accountNumber = await context.SavingsAccounts
            .Where(a => a.Id == accountId).Select(a => a.Number).FirstAsync();

        context.Transactions.Add(new Transaction
        {
            SavingsAccountId = accountId,
            Amount = amount,
            Type = TransactionType.Debit,
            Status = TransactionStatus.Rejected,
            Operation = operation,
            Origin = accountNumber,
            Beneficiary = beneficiary,
            ResponsibleUserId = responsibleUserId,
            CreditCardId = creditCardId,
            LoanId = loanId
        });

        await context.SaveChangesAsync();
    }
}
