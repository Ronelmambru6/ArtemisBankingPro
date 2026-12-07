using ArtemisBankingPro.Core.Application.Dtos.Dashboard;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class DashboardRepository(ApplicationContext context) : IDashboardRepository
{
    // Pagos = operaciones que abonan una obligación financiera (no depósitos, retiros, transferencias ni avances).
    private static readonly TransactionOperation[] PaymentOperations =
        [TransactionOperation.CreditCardPayment, TransactionOperation.LoanPayment];

    public async Task<FinancialIndicatorsDto> GetFinancialIndicatorsAsync(DateTime today)
    {
        var tomorrow = today.AddDays(1);

        var transactions = context.Transactions.AsNoTracking();
        var payments = transactions.Where(t =>
            PaymentOperations.Contains(t.Operation) &&
            t.Status == TransactionStatus.Approved &&
            t.Type == TransactionType.Debit);

        // Cuentas de comercios: cuentan como cuentas del sistema, pero no como productos de clientes.
        var commerceUserIds = context.Commerces.AsNoTracking()
            .Where(c => c.UserId != null)
            .Select(c => c.UserId!);

        var activeAccounts = context.SavingsAccounts.AsNoTracking()
            .Where(a => a.Status == SavingsAccountStatus.Active);

        return new FinancialIndicatorsDto
        {
            TotalTransactions = await transactions.CountAsync(),
            TodayTransactions = await transactions.CountAsync(t => t.CreatedAt >= today && t.CreatedAt < tomorrow),
            TotalPayments = await payments.CountAsync(),
            TodayPayments = await payments.CountAsync(t => t.CreatedAt >= today && t.CreatedAt < tomorrow),
            ActiveLoans = await context.Loans.AsNoTracking().CountAsync(l => l.Status == LoanStatus.Active),
            ActiveCreditCards = await context.CreditCards.AsNoTracking().CountAsync(c => c.Status == CreditCardStatus.Active),
            ActiveSavingsAccounts = await activeAccounts.CountAsync(),
            ActiveClientSavingsAccounts = await activeAccounts.CountAsync(a => !commerceUserIds.Contains(a.UserId))
        };
    }

    public async Task<decimal> GetTotalDebtAsync(IReadOnlyCollection<string> clientIds)
    {
        var loansPending = await context.LoanInstallments.AsNoTracking()
            .Where(i => i.Loan.Status == LoanStatus.Active && clientIds.Contains(i.Loan.UserId))
            .SumAsync(i => i.PendingBalance);

        var cardsDebt = await context.CreditCards.AsNoTracking()
            .Where(c => c.Status == CreditCardStatus.Active && clientIds.Contains(c.UserId))
            .SumAsync(c => c.Debt);

        return loansPending + cardsDebt;
    }
}
