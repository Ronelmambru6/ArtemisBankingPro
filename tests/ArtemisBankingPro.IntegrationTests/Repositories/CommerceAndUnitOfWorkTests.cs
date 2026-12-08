using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Infrastructure.Persistence.Repositories;
using ArtemisBankingPro.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.IntegrationTests.Repositories;

public class CommerceAndUnitOfWorkTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    // ---------------- CommerceRepository ----------------

    [Fact]
    public async Task Comercio_GetByUserIdAsync_EncuentraElComercioDelUsuario()
    {
        _db.Seed(
            TestEntities.NewCommerce("A", "101010101", "a@demo.com", userId: "user-a"),
            TestEntities.NewCommerce("B", "202020202", "b@demo.com"));
        await using var context = _db.CreateContext();
        var repository = new CommerceRepository(context);

        Assert.Equal("A", (await repository.GetByUserIdAsync("user-a"))!.Name);
        Assert.Null(await repository.GetByUserIdAsync("nadie"));
    }

    [Fact]
    public async Task Comercio_RncExistsAsync_ExcluyeElPropioComercioAlEditar()
    {
        var commerce = TestEntities.NewCommerce(rnc: "101010101");
        _db.Seed(commerce);
        await using var context = _db.CreateContext();
        var repository = new CommerceRepository(context);

        Assert.True(await repository.RncExistsAsync("101010101"));
        Assert.False(await repository.RncExistsAsync("101010101", excludeId: commerce.Id));
        Assert.True(await repository.RncExistsAsync("101010101", excludeId: commerce.Id + 1));
        Assert.False(await repository.RncExistsAsync("999999999"));
    }

    [Fact]
    public async Task Comercio_EmailExistsAsync_ExcluyeElPropioComercioAlEditar()
    {
        var commerce = TestEntities.NewCommerce(email: "tienda@demo.com");
        _db.Seed(commerce);
        await using var context = _db.CreateContext();
        var repository = new CommerceRepository(context);

        Assert.True(await repository.EmailExistsAsync("tienda@demo.com"));
        Assert.False(await repository.EmailExistsAsync("tienda@demo.com", excludeId: commerce.Id));
        Assert.False(await repository.EmailExistsAsync("otro@demo.com"));
    }

    [Fact]
    public async Task Comercio_CambioDeEstado_SePersiste()
    {
        var commerce = TestEntities.NewCommerce();
        _db.Seed(commerce);

        await using (var context = _db.CreateContext())
        {
            var repository = new CommerceRepository(context);
            var tracked = (await repository.GetByIdAsync(commerce.Id))!;
            tracked.IsActive = false;
            await repository.UpdateAsync(tracked);
        }

        await using var verify = _db.CreateContext();
        Assert.False((await verify.Commerces.SingleAsync()).IsActive);
    }

    // ---------------- UnitOfWork ----------------

    [Fact]
    public async Task UnitOfWork_SiLaOperacionTerminaBien_ConfirmaLosCambios()
    {
        await using (var context = _db.CreateContext())
        {
            var unitOfWork = new UnitOfWork(context);
            await unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                context.SavingsAccounts.Add(TestEntities.NewAccount("100000001"));
                await context.SaveChangesAsync();
                context.SavingsAccounts.Add(TestEntities.NewAccount("100000002"));
                await context.SaveChangesAsync();
            });
        }

        await using var verify = _db.CreateContext();
        Assert.Equal(2, await verify.SavingsAccounts.CountAsync());
    }

    [Fact]
    public async Task UnitOfWork_SiLaOperacionFalla_RevierteTodoLoGuardado()
    {
        await using (var context = _db.CreateContext())
        {
            var unitOfWork = new UnitOfWork(context);

            await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                context.SavingsAccounts.Add(TestEntities.NewAccount("100000001"));
                await context.SaveChangesAsync();
                throw new InvalidOperationException("falla a mitad de la operación");
            }));
        }

        await using var verify = _db.CreateContext();
        Assert.Equal(0, await verify.SavingsAccounts.CountAsync());
    }

    [Fact]
    public async Task UnitOfWork_ConResultado_DevuelveElValorYConfirma()
    {
        int id;
        await using (var context = _db.CreateContext())
        {
            id = await new UnitOfWork(context).ExecuteInTransactionAsync(async () =>
            {
                var account = TestEntities.NewAccount();
                context.SavingsAccounts.Add(account);
                await context.SaveChangesAsync();
                return account.Id;
            });
        }

        await using var verify = _db.CreateContext();
        Assert.NotNull(await verify.SavingsAccounts.FindAsync(id));
    }

    [Fact]
    public async Task UnitOfWork_OperacionAnidada_SeUneALaTransaccionExterna()
    {
        await using (var context = _db.CreateContext())
        {
            var unitOfWork = new UnitOfWork(context);

            await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                await unitOfWork.ExecuteInTransactionAsync(async () =>
                {
                    context.SavingsAccounts.Add(TestEntities.NewAccount("100000001"));
                    await context.SaveChangesAsync();
                });
                throw new InvalidOperationException("falla después de la operación interna");
            }));
        }

        await using var verify = _db.CreateContext();
        Assert.Equal(0, await verify.SavingsAccounts.CountAsync()); // la interna no confirmó por separado
    }
}
