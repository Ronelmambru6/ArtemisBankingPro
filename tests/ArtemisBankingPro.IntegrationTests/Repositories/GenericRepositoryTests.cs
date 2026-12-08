using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Repositories;
using ArtemisBankingPro.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.IntegrationTests.Repositories;

public class GenericRepositoryTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task AddAsync_PersisteLaEntidadYAsignaId()
    {
        await using var context = _db.CreateContext();
        var repository = new GenericRepository<SavingsAccount>(context);

        var added = await repository.AddAsync(TestEntities.NewAccount(balance: 250.75m));

        Assert.True(added.Id > 0);
        await using var verify = _db.CreateContext();
        var stored = await verify.SavingsAccounts.SingleAsync();
        Assert.Equal("100000001", stored.Number);
        Assert.Equal(250.75m, stored.Balance);
        Assert.Equal(AccountType.Principal, stored.Type);
    }

    [Fact]
    public async Task GetByIdAsync_DevuelveLaEntidadOnullSiNoExiste()
    {
        var account = TestEntities.NewAccount();
        _db.Seed(account);
        await using var context = _db.CreateContext();
        var repository = new GenericRepository<SavingsAccount>(context);

        var found = await repository.GetByIdAsync(account.Id);
        var missing = await repository.GetByIdAsync(9999);

        Assert.NotNull(found);
        Assert.Equal(account.Number, found!.Number);
        Assert.Null(missing);
    }

    [Fact]
    public async Task UpdateAsync_EntidadRastreada_GuardaLosCambios()
    {
        var account = TestEntities.NewAccount(balance: 100m);
        _db.Seed(account);

        await using (var context = _db.CreateContext())
        {
            var repository = new GenericRepository<SavingsAccount>(context);
            var tracked = (await repository.GetByIdAsync(account.Id))!;
            tracked.Balance = 400m;
            await repository.UpdateAsync(tracked);
        }

        await using var verify = _db.CreateContext();
        Assert.Equal(400m, (await verify.SavingsAccounts.SingleAsync()).Balance);
    }

    [Fact]
    public async Task UpdateAsync_EntidadDesconectada_GuardaLosCambios()
    {
        var account = TestEntities.NewAccount(balance: 100m);
        _db.Seed(account);

        List<SavingsAccount> detached;
        await using (var reader = _db.CreateContext())
            detached = await new GenericRepository<SavingsAccount>(reader).GetAllAsync(); // AsNoTracking

        detached[0].Status = SavingsAccountStatus.Cancelled;
        await using (var context = _db.CreateContext())
            await new GenericRepository<SavingsAccount>(context).UpdateAsync(detached[0]);

        await using var verify = _db.CreateContext();
        Assert.Equal(SavingsAccountStatus.Cancelled, (await verify.SavingsAccounts.SingleAsync()).Status);
    }

    [Fact]
    public async Task DeleteAsync_EliminaLaFila()
    {
        var account = TestEntities.NewAccount();
        _db.Seed(account);

        await using (var context = _db.CreateContext())
        {
            var repository = new GenericRepository<SavingsAccount>(context);
            await repository.DeleteAsync((await repository.GetByIdAsync(account.Id))!);
        }

        await using var verify = _db.CreateContext();
        Assert.Empty(await verify.SavingsAccounts.ToListAsync());
    }

    [Fact]
    public async Task FindAsync_AnyAsync_CountAsync_FiltranPorPredicado()
    {
        _db.Seed(
            TestEntities.NewAccount("100000001", userId: "a", balance: 10m),
            TestEntities.NewAccount("100000002", userId: "a", balance: 20m),
            TestEntities.NewAccount("100000003", userId: "b", balance: 30m));
        await using var context = _db.CreateContext();
        var repository = new GenericRepository<SavingsAccount>(context);

        var ofA = await repository.FindAsync(x => x.UserId == "a");

        Assert.Equal(2, ofA.Count);
        Assert.True(await repository.AnyAsync(x => x.UserId == "b"));
        Assert.False(await repository.AnyAsync(x => x.UserId == "c"));
        Assert.Equal(3, await repository.CountAsync());
        Assert.Equal(1, await repository.CountAsync(x => x.UserId == "b"));
        Assert.Equal(3, (await repository.GetAllAsync()).Count);
    }
}
