using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Repositories;
using ArtemisBankingPro.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.IntegrationTests.Repositories;

public class PaymentRepositoryTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    // ---------------- Consultas ----------------

    [Fact]
    public async Task Consultas_SoloDevuelvenProductosActivos()
    {
        _db.Seed(
            TestEntities.NewAccount("100000001"),
            TestEntities.NewAccount("100000002", status: SavingsAccountStatus.Cancelled),
            TestEntities.NewCard("4111111111111111", debt: 120m),
            TestEntities.NewCard("4222222222222222", status: CreditCardStatus.Cancelled),
            TestEntities.NewLoan("900000001", installments: 3, installmentAmount: 100m));
        await using var context = _db.CreateContext();
        var repository = new PaymentRepository(context);

        Assert.Equal(1000m, (await repository.GetActiveAccountAsync("100000001"))!.Balance);
        Assert.Null(await repository.GetActiveAccountAsync("100000002"));

        var card = await repository.GetActiveCardAsync("4111111111111111");
        Assert.Equal(120m, card!.Debt);
        Assert.Equal("1111", card.LastFourDigits);
        Assert.Null(await repository.GetActiveCardAsync("4222222222222222"));

        var loan = await repository.GetActiveLoanAsync("900000001");
        Assert.Equal(300m, loan!.PendingAmount);
        Assert.True(loan.HasPendingInstallments);
    }

    // ---------------- Pago a tarjeta ----------------

    [Fact]
    public async Task PagoATarjeta_Aprobado_DescuentaLaCuentaYLaDeudaYRegistraElDebito()
    {
        var account = TestEntities.NewAccount("100000001", balance: 1000m);
        var card = TestEntities.NewCard("4111111111111111", limit: 5000m, debt: 800m);
        _db.Seed(account, card);

        bool applied;
        await using (var context = _db.CreateContext())
            applied = await new PaymentRepository(context).ApplyCardPaymentAsync(account.Id, card.Id, 300m, "cajero-1");

        Assert.True(applied);
        await using var verify = _db.CreateContext();
        Assert.Equal(700m, (await verify.SavingsAccounts.SingleAsync()).Balance);
        var storedCard = await verify.CreditCards.SingleAsync();
        Assert.Equal(500m, storedCard.Debt);
        Assert.Equal(4500m, storedCard.AvailableCredit);

        var movement = await verify.Transactions.SingleAsync();
        Assert.Equal(TransactionType.Debit, movement.Type);
        Assert.Equal(TransactionOperation.CreditCardPayment, movement.Operation);
        Assert.Equal("1111", movement.Beneficiary);
        Assert.Equal(card.Id, movement.CreditCardId);
    }

    [Theory]
    [InlineData(5000, 800, 900)]   // más que la deuda de la tarjeta
    [InlineData(100, 800, 200)]    // más que el saldo de la cuenta
    [InlineData(1000, 100, 200)]   // más que la deuda de la tarjeta
    public async Task PagoATarjeta_ExcedeSaldoODeuda_NoCambiaNada(int balance, int debt, int amount)
    {
        var account = TestEntities.NewAccount("100000001", balance: balance);
        var card = TestEntities.NewCard("4111111111111111", debt: debt);
        _db.Seed(account, card);

        bool applied;
        await using (var context = _db.CreateContext())
            applied = await new PaymentRepository(context).ApplyCardPaymentAsync(account.Id, card.Id, amount, "cajero-1");

        Assert.False(applied);
        await using var verify = _db.CreateContext();
        Assert.Equal(balance, (await verify.SavingsAccounts.SingleAsync()).Balance);
        Assert.Equal(debt, (await verify.CreditCards.SingleAsync()).Debt);
        Assert.Empty(await verify.Transactions.ToListAsync());
    }

    // ---------------- Pago a préstamo ----------------

    [Fact]
    public async Task PagoAPrestamo_ParcialAplicaDesdeLaCuotaMasAntigua()
    {
        var account = TestEntities.NewAccount("100000001", balance: 1000m);
        var loan = TestEntities.NewLoan("900000001", installments: 3, installmentAmount: 100m);
        _db.Seed(account, loan);

        bool applied;
        await using (var context = _db.CreateContext())
            applied = await new PaymentRepository(context).ApplyLoanPaymentAsync(account.Id, loan.Id, 150m, "cajero-1");

        Assert.True(applied);
        await using var verify = _db.CreateContext();
        Assert.Equal(850m, (await verify.SavingsAccounts.SingleAsync()).Balance);

        var installments = await verify.LoanInstallments.OrderBy(i => i.Number).ToListAsync();
        Assert.Equal(InstallmentStatus.Paid, installments[0].Status);
        Assert.Equal(0m, installments[0].PendingBalance);
        Assert.Equal(InstallmentStatus.PartiallyPaid, installments[1].Status);
        Assert.Equal(50m, installments[1].PendingBalance);
        Assert.Equal(InstallmentStatus.Pending, installments[2].Status);
        Assert.Equal(100m, installments[2].PendingBalance);
        Assert.Equal(LoanStatus.Active, (await verify.Loans.SingleAsync()).Status);

        var movement = await verify.Transactions.SingleAsync();
        Assert.Equal(TransactionOperation.LoanPayment, movement.Operation);
        Assert.Equal("900000001", movement.Beneficiary);
        Assert.Equal(loan.Id, movement.LoanId);
    }

    [Fact]
    public async Task PagoAPrestamo_TotalCompletaElPrestamo()
    {
        var account = TestEntities.NewAccount("100000001", balance: 1000m);
        var loan = TestEntities.NewLoan("900000001", installments: 3, installmentAmount: 100m);
        _db.Seed(account, loan);

        await using (var context = _db.CreateContext())
            Assert.True(await new PaymentRepository(context).ApplyLoanPaymentAsync(account.Id, loan.Id, 300m, "cajero-1"));

        await using var verify = _db.CreateContext();
        Assert.Equal(LoanStatus.Completed, (await verify.Loans.SingleAsync()).Status);
        Assert.All(await verify.LoanInstallments.ToListAsync(), i => Assert.Equal(InstallmentStatus.Paid, i.Status));
        Assert.Equal(700m, (await verify.SavingsAccounts.SingleAsync()).Balance);
    }

    [Fact]
    public async Task PagoAPrestamo_MayorQueLoPendiente_NoCambiaNada()
    {
        var account = TestEntities.NewAccount("100000001", balance: 5000m);
        var loan = TestEntities.NewLoan("900000001", installments: 3, installmentAmount: 100m);
        _db.Seed(account, loan);

        bool applied;
        await using (var context = _db.CreateContext())
            applied = await new PaymentRepository(context).ApplyLoanPaymentAsync(account.Id, loan.Id, 400m, "cajero-1");

        Assert.False(applied);
        await using var verify = _db.CreateContext();
        Assert.Equal(5000m, (await verify.SavingsAccounts.SingleAsync()).Balance);
        Assert.All(await verify.LoanInstallments.ToListAsync(), i => Assert.Equal(100m, i.PendingBalance));
        Assert.Empty(await verify.Transactions.ToListAsync());
    }

    [Fact]
    public async Task PagoRechazado_RegistraLaTransaccionRechazadaSinMoverDinero()
    {
        var account = TestEntities.NewAccount("100000001", balance: 10m);
        _db.Seed(account);

        await using (var context = _db.CreateContext())
            await new PaymentRepository(context).RegisterRejectedAsync(
                account.Id, 500m, "1111", TransactionOperation.CreditCardPayment, "cajero-1");

        await using var verify = _db.CreateContext();
        var rejected = await verify.Transactions.SingleAsync();
        Assert.Equal(TransactionStatus.Rejected, rejected.Status);
        Assert.Equal(TransactionOperation.CreditCardPayment, rejected.Operation);
        Assert.Equal("100000001", rejected.Origin);
        Assert.Equal(10m, (await verify.SavingsAccounts.SingleAsync()).Balance);
    }
}
