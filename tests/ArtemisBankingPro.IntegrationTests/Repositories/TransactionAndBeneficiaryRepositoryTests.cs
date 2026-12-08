using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Infrastructure.Persistence.Repositories;
using ArtemisBankingPro.IntegrationTests.Support;

namespace ArtemisBankingPro.IntegrationTests.Repositories;

public class TransactionAndBeneficiaryRepositoryTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Transacciones_GetByAccountAsync_DevuelveLasDeLaCuentaDeLaMasRecienteALaMasAntigua()
    {
        var account = TestEntities.NewAccount("100000001");
        var other = TestEntities.NewAccount("100000002");
        _db.Seed(account, other);
        _db.Seed(
            TestEntities.NewTransaction(account.Id, 10m, createdAt: new DateTime(2026, 7, 1, 9, 0, 0)),
            TestEntities.NewTransaction(account.Id, 20m, createdAt: new DateTime(2026, 7, 3, 9, 0, 0)),
            TestEntities.NewTransaction(account.Id, 30m, createdAt: new DateTime(2026, 7, 2, 9, 0, 0)),
            TestEntities.NewTransaction(other.Id, 99m, createdAt: new DateTime(2026, 7, 4, 9, 0, 0)));
        await using var context = _db.CreateContext();

        var list = await new TransactionRepository(context).GetByAccountAsync(account.Id);

        Assert.Equal(new[] { 20m, 30m, 10m }, list.Select(t => t.Amount).ToArray());
    }

    [Fact]
    public async Task Transacciones_GetByDateAsync_SoloIncluyeElDiaIndicado()
    {
        var account = TestEntities.NewAccount();
        _db.Seed(account);
        _db.Seed(
            TestEntities.NewTransaction(account.Id, 1m, createdAt: new DateTime(2026, 7, 1, 23, 59, 59)),
            TestEntities.NewTransaction(account.Id, 2m, createdAt: new DateTime(2026, 7, 2, 0, 0, 0)),
            TestEntities.NewTransaction(account.Id, 3m, createdAt: new DateTime(2026, 7, 2, 18, 30, 0)),
            TestEntities.NewTransaction(account.Id, 4m, createdAt: new DateTime(2026, 7, 3, 0, 0, 0)));
        await using var context = _db.CreateContext();

        var list = await new TransactionRepository(context).GetByDateAsync(new DateTime(2026, 7, 2, 12, 0, 0));

        Assert.Equal(new[] { 2m, 3m }, list.OrderBy(t => t.Amount).Select(t => t.Amount).ToArray());
    }

    [Fact]
    public async Task Beneficiarios_GetByUserAsync_IncluyeLaCuentaYOrdenaDelMasRecienteAlMasAntiguo()
    {
        var first = TestEntities.NewAccount("100000001", userId: "otro-1");
        var second = TestEntities.NewAccount("100000002", userId: "otro-2");
        _db.Seed(first, second);
        _db.Seed(
            new Beneficiary { UserId = "cliente-1", SavingsAccountId = first.Id, CreatedAt = new DateTime(2026, 1, 1) },
            new Beneficiary { UserId = "cliente-1", SavingsAccountId = second.Id, CreatedAt = new DateTime(2026, 2, 1) },
            new Beneficiary { UserId = "cliente-2", SavingsAccountId = first.Id });
        await using var context = _db.CreateContext();

        var list = await new BeneficiaryRepository(context).GetByUserAsync("cliente-1");

        Assert.Equal(new[] { "100000002", "100000001" }, list.Select(b => b.SavingsAccount.Number).ToArray());
    }

    [Fact]
    public async Task Beneficiarios_ExistsAsync_DetectaDuplicadosPorUsuario()
    {
        var account = TestEntities.NewAccount();
        _db.Seed(account);
        _db.Seed(new Beneficiary { UserId = "cliente-1", SavingsAccountId = account.Id });
        await using var context = _db.CreateContext();
        var repository = new BeneficiaryRepository(context);

        Assert.True(await repository.ExistsAsync("cliente-1", account.Id));
        Assert.False(await repository.ExistsAsync("cliente-2", account.Id));
    }

    [Fact]
    public async Task Beneficiarios_DeleteAsync_ElimaElBeneficiarioPeroNoLaCuenta()
    {
        var account = TestEntities.NewAccount();
        var beneficiary = new Beneficiary { UserId = "cliente-1", SavingsAccountId = account.Id };
        _db.Seed(account);
        beneficiary.SavingsAccountId = account.Id;
        _db.Seed(beneficiary);

        await using (var context = _db.CreateContext())
        {
            var repository = new BeneficiaryRepository(context);
            await repository.DeleteAsync((await repository.GetByIdAsync(beneficiary.Id))!);
        }

        await using var verify = _db.CreateContext();
        Assert.Empty(await new BeneficiaryRepository(verify).GetByUserAsync("cliente-1"));
        Assert.NotNull(await new SavingsAccountRepository(verify).GetByNumberAsync(account.Number));
    }
}
