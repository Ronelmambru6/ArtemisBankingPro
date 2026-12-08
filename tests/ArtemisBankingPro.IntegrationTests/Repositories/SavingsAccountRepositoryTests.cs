using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Repositories;
using ArtemisBankingPro.IntegrationTests.Support;

namespace ArtemisBankingPro.IntegrationTests.Repositories;

public class SavingsAccountRepositoryTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task GetByNumberAsync_EncuentraLaCuentaPorSuNumero()
    {
        _db.Seed(TestEntities.NewAccount("100000001"), TestEntities.NewAccount("100000002"));
        await using var context = _db.CreateContext();

        var found = await new SavingsAccountRepository(context).GetByNumberAsync("100000002");
        var missing = await new SavingsAccountRepository(context).GetByNumberAsync("999999999");

        Assert.Equal("100000002", found!.Number);
        Assert.Null(missing);
    }

    [Fact]
    public async Task GetByUserAsync_DevuelveSoloLasDelUsuarioConLaPrincipalPrimero()
    {
        _db.Seed(
            TestEntities.NewAccount("100000001", type: AccountType.Secondary, createdAt: new DateTime(2026, 1, 1)),
            TestEntities.NewAccount("100000002", type: AccountType.Principal, createdAt: new DateTime(2026, 2, 1)),
            TestEntities.NewAccount("100000003", type: AccountType.Secondary, createdAt: new DateTime(2026, 3, 1)),
            TestEntities.NewAccount("100000004", userId: "otro"));
        await using var context = _db.CreateContext();

        var accounts = await new SavingsAccountRepository(context).GetByUserAsync(TestEntities.UserId);

        Assert.Equal(new[] { "100000002", "100000001", "100000003" }, accounts.Select(a => a.Number).ToArray());
    }

    [Fact]
    public async Task GetActivePrincipalAsync_IgnoraCuentasCanceladasYSecundarias()
    {
        _db.Seed(
            TestEntities.NewAccount("100000001", type: AccountType.Principal, status: SavingsAccountStatus.Cancelled),
            TestEntities.NewAccount("100000002", type: AccountType.Secondary));
        await using var context = _db.CreateContext();

        Assert.Null(await new SavingsAccountRepository(context).GetActivePrincipalAsync(TestEntities.UserId));

        _db.Seed(TestEntities.NewAccount("100000003", type: AccountType.Principal));
        await using var other = _db.CreateContext();
        var principal = await new SavingsAccountRepository(other).GetActivePrincipalAsync(TestEntities.UserId);

        Assert.Equal("100000003", principal!.Number);
    }

    [Fact]
    public async Task NumberExistsAsync_DetectaNumerosYaUsados()
    {
        _db.Seed(TestEntities.NewAccount("100000001"));
        await using var context = _db.CreateContext();
        var repository = new SavingsAccountRepository(context);

        Assert.True(await repository.NumberExistsAsync("100000001"));
        Assert.False(await repository.NumberExistsAsync("100000009"));
    }
}
