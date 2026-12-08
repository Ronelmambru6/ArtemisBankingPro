using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.IntegrationTests.Repositories;

/// <summary>Verifica que el esquema (índices únicos, llaves foráneas, CHECK y enums como texto) lo hace cumplir la base de datos.</summary>
public class DatabaseConstraintsTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private async Task AssertRejectedByDatabaseAsync(params object[] entities)
    {
        await using var context = _db.CreateContext();
        context.AddRange(entities);
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task NumeroDeCuenta_NoPuedeRepetirse()
    {
        _db.Seed(TestEntities.NewAccount("100000001"));

        await AssertRejectedByDatabaseAsync(TestEntities.NewAccount("100000001", userId: "otro"));
    }

    [Fact]
    public async Task NumeroDeTarjeta_NoPuedeRepetirse()
    {
        _db.Seed(TestEntities.NewCard("4111111111111111"));

        await AssertRejectedByDatabaseAsync(TestEntities.NewCard("4111111111111111", userId: "otro"));
    }

    [Fact]
    public async Task NumeroDePrestamo_NoPuedeRepetirse()
    {
        _db.Seed(TestEntities.NewLoan("900000001"));

        await AssertRejectedByDatabaseAsync(TestEntities.NewLoan("900000001", userId: "otro"));
    }

    [Fact]
    public async Task Beneficiario_NoPuedeRegistrarseDosVecesParaElMismoUsuario()
    {
        var account = TestEntities.NewAccount();
        _db.Seed(account);
        _db.Seed(new Beneficiary { UserId = "cliente-1", SavingsAccountId = account.Id });

        await AssertRejectedByDatabaseAsync(new Beneficiary { UserId = "cliente-1", SavingsAccountId = account.Id });
    }

    [Fact]
    public async Task Comercio_RncYCorreoSonUnicos()
    {
        _db.Seed(TestEntities.NewCommerce(rnc: "101010101", email: "a@demo.com"));

        await AssertRejectedByDatabaseAsync(TestEntities.NewCommerce(name: "Otro", rnc: "101010101", email: "b@demo.com"));
        await AssertRejectedByDatabaseAsync(TestEntities.NewCommerce(name: "Otro", rnc: "202020202", email: "a@demo.com"));
    }

    [Fact]
    public async Task Comercio_UsuarioAsociadoEsUnicoPeroVariosSinUsuarioSonValidos()
    {
        _db.Seed(
            TestEntities.NewCommerce("A", "101010101", "a@demo.com", userId: null),
            TestEntities.NewCommerce("B", "202020202", "b@demo.com", userId: null),
            TestEntities.NewCommerce("C", "303030303", "c@demo.com", userId: "user-c"));

        await AssertRejectedByDatabaseAsync(TestEntities.NewCommerce("D", "404040404", "d@demo.com", userId: "user-c"));
    }

    [Fact]
    public async Task Tarjeta_DeudaNegativaYLimiteCeroSonRechazados()
    {
        await AssertRejectedByDatabaseAsync(TestEntities.NewCard("4111111111111111", debt: -1m));
        await AssertRejectedByDatabaseAsync(TestEntities.NewCard("4222222222222222", limit: 0m));
    }

    [Fact]
    public async Task Transaccion_ConMontoCeroEsRechazada()
    {
        var account = TestEntities.NewAccount();
        _db.Seed(account);

        await AssertRejectedByDatabaseAsync(TestEntities.NewTransaction(account.Id, amount: 0m));
    }

    [Fact]
    public async Task Prestamo_PlazoQueNoEsMultiploDeSeisEsRechazado()
    {
        var loan = TestEntities.NewLoan();
        loan.TermInMonths = 7;

        await AssertRejectedByDatabaseAsync(loan);
    }

    [Fact]
    public async Task Cuenta_ConMovimientosNoSePuedeEliminar()
    {
        var account = TestEntities.NewAccount();
        _db.Seed(account);
        _db.Seed(TestEntities.NewTransaction(account.Id));

        await using var context = _db.CreateContext();
        context.SavingsAccounts.Remove(await context.SavingsAccounts.SingleAsync());

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Transaccion_ConCuentaInexistenteViolaLaLlaveForanea()
    {
        await AssertRejectedByDatabaseAsync(TestEntities.NewTransaction(accountId: 9999));
    }

    [Fact]
    public async Task Enums_SeGuardanComoTexto()
    {
        _db.Seed(TestEntities.NewAccount(type: AccountType.Secondary, status: SavingsAccountStatus.Cancelled));
        await using var context = _db.CreateContext();

        var types = await context.Database.SqlQueryRaw<string>("SELECT Type AS Value FROM SavingsAccounts").ToListAsync();
        var statuses = await context.Database.SqlQueryRaw<string>("SELECT Status AS Value FROM SavingsAccounts").ToListAsync();

        Assert.Equal("Secondary", Assert.Single(types));
        Assert.Equal("Cancelled", Assert.Single(statuses));
    }
}
