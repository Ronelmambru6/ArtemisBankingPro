using ArtemisBankingPro.Core.Application.Dtos.CashAdvance;
using ArtemisBankingPro.Core.Application.Dtos.HermesPay;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Repositories;
using ArtemisBankingPro.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.IntegrationTests.Repositories;

/// <summary>Avances de efectivo y Hermes Pay: operaciones sobre tarjeta, cuenta y consumos en una sola transacción.</summary>
public class CardOperationsRepositoryTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private static readonly DateTime Now = new(2026, 7, 1, 15, 40, 0);

    public void Dispose() => _db.Dispose();

    // ---------------- Avance de efectivo ----------------

    [Fact]
    public async Task Avance_Aprobado_AcreditaLaCuentaYCargaMontoMasInteresALaDeuda()
    {
        var account = TestEntities.NewAccount("100000001", balance: 100m);
        var card = TestEntities.NewCard("4111111111111111", limit: 5000m, debt: 0m);
        _db.Seed(account, card);

        CashAdvanceOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new CashAdvanceRepository(context).ProcessAsync(card.Id, account.Id, 1000m, 1062.5m, TestEntities.UserId, Now);

        Assert.Equal(CashAdvanceOutcome.Approved, outcome);
        await using var verify = _db.CreateContext();
        Assert.Equal(1100m, (await verify.SavingsAccounts.SingleAsync()).Balance);
        Assert.Equal(1062.5m, (await verify.CreditCards.SingleAsync()).Debt);

        var consumption = await verify.CardConsumptions.SingleAsync();
        Assert.True(consumption.IsCashAdvance);
        Assert.Equal(ConsumptionStatus.Approved, consumption.Status);
        Assert.Equal(1062.5m, consumption.Amount);
        Assert.Null(consumption.CommerceId);

        var movement = await verify.Transactions.SingleAsync();
        Assert.Equal(TransactionType.Credit, movement.Type);
        Assert.Equal(TransactionOperation.CashAdvance, movement.Operation);
        Assert.Equal(1000m, movement.Amount);
        Assert.Equal("1111", movement.Origin);
    }

    [Fact]
    public async Task Avance_SinCreditoDisponible_RegistraConsumoRechazadoSinCambiarSaldos()
    {
        var account = TestEntities.NewAccount("100000001", balance: 100m);
        var card = TestEntities.NewCard("4111111111111111", limit: 500m, debt: 300m);
        _db.Seed(account, card);

        CashAdvanceOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new CashAdvanceRepository(context).ProcessAsync(card.Id, account.Id, 200m, 212.5m, TestEntities.UserId, Now);

        Assert.Equal(CashAdvanceOutcome.InsufficientCredit, outcome);
        await using var verify = _db.CreateContext();
        Assert.Equal(100m, (await verify.SavingsAccounts.SingleAsync()).Balance);
        Assert.Equal(300m, (await verify.CreditCards.SingleAsync()).Debt);
        Assert.Equal(ConsumptionStatus.Rejected, (await verify.CardConsumptions.SingleAsync()).Status);
        Assert.Empty(await verify.Transactions.ToListAsync());
    }

    [Fact]
    public async Task Avance_TarjetaDeOtroUsuario_NoEstaDisponible()
    {
        var account = TestEntities.NewAccount("100000001");
        var card = TestEntities.NewCard("4111111111111111", userId: "otro");
        _db.Seed(account, card);

        CashAdvanceOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new CashAdvanceRepository(context).ProcessAsync(card.Id, account.Id, 100m, 106.25m, TestEntities.UserId, Now);

        Assert.Equal(CashAdvanceOutcome.NotAvailable, outcome);
        await using var verify = _db.CreateContext();
        Assert.Empty(await verify.CardConsumptions.ToListAsync());
    }

    [Fact]
    public async Task Avance_ListadosSoloIncluyenProductosActivosDelUsuario()
    {
        _db.Seed(
            TestEntities.NewAccount("100000001"),
            TestEntities.NewAccount("100000002", status: SavingsAccountStatus.Cancelled),
            TestEntities.NewCard("4111111111111111"),
            TestEntities.NewCard("4222222222222222", status: CreditCardStatus.Cancelled),
            TestEntities.NewCard("4333333333333333", userId: "otro"));
        await using var context = _db.CreateContext();
        var repository = new CashAdvanceRepository(context);

        IReadOnlyList<CashAdvanceCardDto> cards = await repository.GetActiveCardsAsync(TestEntities.UserId);
        IReadOnlyList<CashAdvanceAccountDto> accounts = await repository.GetActiveAccountsAsync(TestEntities.UserId);

        Assert.Equal("1111", Assert.Single(cards).LastFour);
        Assert.Equal("100000001", Assert.Single(accounts).Number);
    }

    // ---------------- Hermes Pay ----------------

    private (Commerce commerce, SavingsAccount account, CreditCard card) SeedHermes(decimal limit = 500m, decimal debt = 300m)
    {
        var commerce = TestEntities.NewCommerce(userId: "user-comercio");
        var account = TestEntities.NewAccount("200000001", "user-comercio", balance: 0m, type: AccountType.Principal);
        var card = TestEntities.NewCard("5555666677778888", "cliente-1", limit, debt);
        _db.Seed(commerce, account, card);
        return (commerce, account, card);
    }

    [Fact]
    public async Task HermesPay_Consultas_ResuelvenComercioCuentaPrincipalYTarjeta()
    {
        var (commerce, _, card) = SeedHermes();
        _db.Seed(TestEntities.NewAccount("200000002", "user-comercio", type: AccountType.Secondary));
        await using var context = _db.CreateContext();
        var repository = new HermesPayRepository(context);

        Assert.Equal("Tienda Demo", (await repository.GetCommerceByIdAsync(commerce.Id))!.Name);
        Assert.Equal(commerce.Id, (await repository.GetCommerceByUserIdAsync("user-comercio"))!.Id);
        Assert.Null(await repository.GetCommerceByIdAsync(9999));
        Assert.Equal("200000001", (await repository.GetActivePrincipalAccountAsync("user-comercio"))!.Number);
        Assert.Null(await repository.GetActivePrincipalAccountAsync("sin-cuenta"));

        var storedCard = await repository.GetCardByNumberAsync("5555666677778888");
        Assert.Equal(card.Id, storedCard!.Id);
        Assert.Equal(64, storedCard.CvcHash.Length);
        Assert.Equal("8888", storedCard.LastFourDigits);
    }

    [Fact]
    public async Task HermesPay_PagoAprobado_AumentaDeudaAcreditaComercioYRegistraConsumoYCredito()
    {
        var (commerce, account, card) = SeedHermes(limit: 500m, debt: 300m);

        HermesPaymentOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new HermesPayRepository(context).ProcessPaymentAsync(card.Id, commerce.Id, account.Id, 200m, "admin-1", Now);

        Assert.Equal(HermesPaymentOutcome.Approved, outcome);
        await using var verify = _db.CreateContext();
        var storedCard = await verify.CreditCards.SingleAsync();
        Assert.Equal(500m, storedCard.Debt);
        Assert.Equal(0m, storedCard.AvailableCredit);
        Assert.Equal(200m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == account.Id)).Balance);

        var consumption = await verify.CardConsumptions.SingleAsync();
        Assert.Equal(ConsumptionStatus.Approved, consumption.Status);
        Assert.Equal(commerce.Id, consumption.CommerceId);
        Assert.False(consumption.IsCashAdvance);
        Assert.Equal(Now, consumption.CreatedAt);

        var movement = await verify.Transactions.SingleAsync();
        Assert.Equal(TransactionType.Credit, movement.Type);
        Assert.Equal(TransactionStatus.Approved, movement.Status);
        Assert.Equal(TransactionOperation.CommercePayment, movement.Operation);
        Assert.Equal("8888", movement.Origin);
        Assert.Equal("200000001", movement.Beneficiary);
    }

    [Fact]
    public async Task HermesPay_MontoQueExcedeElCredito_RegistraConsumoRechazadoSinMoverDinero()
    {
        var (commerce, account, card) = SeedHermes(limit: 500m, debt: 300m);

        HermesPaymentOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new HermesPayRepository(context).ProcessPaymentAsync(card.Id, commerce.Id, account.Id, 201m, "admin-1", Now);

        Assert.Equal(HermesPaymentOutcome.InsufficientCredit, outcome);
        await using var verify = _db.CreateContext();
        Assert.Equal(300m, (await verify.CreditCards.SingleAsync()).Debt);
        Assert.Equal(0m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == account.Id)).Balance);
        var consumption = await verify.CardConsumptions.SingleAsync();
        Assert.Equal(ConsumptionStatus.Rejected, consumption.Status);
        Assert.Equal(commerce.Id, consumption.CommerceId);
        Assert.Empty(await verify.Transactions.ToListAsync());
    }

    [Fact]
    public async Task HermesPay_TarjetaCancelada_NoEstaDisponible()
    {
        var (commerce, account, card) = SeedHermes();
        await using (var context = _db.CreateContext())
        {
            var tracked = await context.CreditCards.SingleAsync();
            tracked.Status = CreditCardStatus.Cancelled;
            await context.SaveChangesAsync();
        }

        HermesPaymentOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new HermesPayRepository(context).ProcessPaymentAsync(card.Id, commerce.Id, account.Id, 50m, "admin-1", Now);

        Assert.Equal(HermesPaymentOutcome.NotAvailable, outcome);
    }

    [Fact]
    public async Task HermesPay_Listado_SoloPagosRecibidosPaginadosDelMasRecienteAlMasAntiguo()
    {
        var (_, account, _) = SeedHermes();
        _db.Seed(
            TestEntities.NewTransaction(account.Id, 10m, operation: TransactionOperation.CommercePayment, origin: "1111", createdAt: new DateTime(2026, 7, 1, 10, 0, 0)),
            TestEntities.NewTransaction(account.Id, 20m, operation: TransactionOperation.CommercePayment, origin: "2222", createdAt: new DateTime(2026, 7, 3, 10, 0, 0)),
            TestEntities.NewTransaction(account.Id, 30m, operation: TransactionOperation.CommercePayment, origin: "3333", createdAt: new DateTime(2026, 7, 2, 10, 0, 0)),
            TestEntities.NewTransaction(account.Id, 999m, operation: TransactionOperation.Deposit, createdAt: new DateTime(2026, 7, 4, 10, 0, 0)));
        await using var context = _db.CreateContext();
        var repository = new HermesPayRepository(context);

        var first = await repository.GetReceivedPaymentsAsync("user-comercio", page: 1, pageSize: 2);
        var second = await repository.GetReceivedPaymentsAsync("user-comercio", page: 2, pageSize: 2);

        Assert.Equal(3, first.TotalRecords);
        Assert.Equal(2, first.TotalPages);
        Assert.Equal(new[] { 20m, 30m }, first.Data.Select(t => t.Amount).ToArray());
        Assert.Equal(new[] { 10m }, second.Data.Select(t => t.Amount).ToArray());
        Assert.Equal("2222", first.Data[0].Origin);
    }
}
