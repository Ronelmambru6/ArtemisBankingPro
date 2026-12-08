using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Repositories;
using ArtemisBankingPro.IntegrationTests.Support;

namespace ArtemisBankingPro.IntegrationTests.Repositories;

public class CreditCardRepositoryTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task GetByNumberAsync_YNumberExistsAsync_BuscanPorNumero()
    {
        _db.Seed(TestEntities.NewCard("4111111111111111"));
        await using var context = _db.CreateContext();
        var repository = new CreditCardRepository(context);

        Assert.Equal("4111111111111111", (await repository.GetByNumberAsync("4111111111111111"))!.Number);
        Assert.Null(await repository.GetByNumberAsync("4999999999999999"));
        Assert.True(await repository.NumberExistsAsync("4111111111111111"));
        Assert.False(await repository.NumberExistsAsync("4999999999999999"));
    }

    [Fact]
    public async Task GetByUserAsync_DevuelveLasDelUsuarioDeLaMasRecienteALaMasAntigua()
    {
        _db.Seed(
            TestEntities.NewCard("4111111111111111", createdAt: new DateTime(2026, 1, 1)),
            TestEntities.NewCard("4222222222222222", createdAt: new DateTime(2026, 3, 1)),
            TestEntities.NewCard("4333333333333333", userId: "otro"));
        await using var context = _db.CreateContext();

        var cards = await new CreditCardRepository(context).GetByUserAsync(TestEntities.UserId);

        Assert.Equal(new[] { "4222222222222222", "4111111111111111" }, cards.Select(c => c.Number).ToArray());
    }

    [Fact]
    public async Task GetWithConsumptionsAsync_IncluyeConsumosOrdenadosYSuComercio()
    {
        var commerce = TestEntities.NewCommerce();
        _db.Seed(commerce);
        var card = TestEntities.NewCard(debt: 300m);
        card.Consumptions.Add(new CardConsumption { Amount = 100m, CommerceId = commerce.Id, Status = ConsumptionStatus.Approved, CreatedAt = new DateTime(2026, 5, 1) });
        card.Consumptions.Add(new CardConsumption { Amount = 200m, IsCashAdvance = true, Status = ConsumptionStatus.Approved, CreatedAt = new DateTime(2026, 6, 1) });
        _db.Seed(card);
        await using var context = _db.CreateContext();

        var loaded = await new CreditCardRepository(context).GetWithConsumptionsAsync(card.Id);

        Assert.NotNull(loaded);
        Assert.Equal(new[] { 200m, 100m }, loaded!.Consumptions.Select(c => c.Amount).ToArray());
        Assert.Null(loaded.Consumptions.First().Commerce);
        Assert.Equal("Tienda Demo", loaded.Consumptions.Last().Commerce!.Name);
    }

    [Fact]
    public async Task GetWithConsumptionsAsync_TarjetaInexistenteDevuelveNull()
    {
        await using var context = _db.CreateContext();

        Assert.Null(await new CreditCardRepository(context).GetWithConsumptionsAsync(999));
    }

    [Fact]
    public async Task AddAsync_GuardaLaTarjetaConSuHashDeCvc()
    {
        await using (var context = _db.CreateContext())
            await new CreditCardRepository(context).AddAsync(TestEntities.NewCard(limit: 7500.50m));

        await using var verify = _db.CreateContext();
        var stored = await new CreditCardRepository(verify).GetByNumberAsync("4111111111111111");
        Assert.Equal(7500.50m, stored!.CreditLimit);
        Assert.Equal(64, stored.CvcHash.Length);
        Assert.Equal(CreditCardStatus.Active, stored.Status);
    }
}
