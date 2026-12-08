using ArtemisBankingPro.Core.Application.Dtos.OwnTransfer;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Repositories;
using ArtemisBankingPro.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.IntegrationTests.Repositories;

public class TransferRepositoriesTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private static readonly DateTime Now = new(2026, 7, 1, 15, 40, 0);

    public void Dispose() => _db.Dispose();

    // ---------------- Transferencia a terceros (cajero) ----------------

    [Fact]
    public async Task Terceros_Aprobada_ActualizaAmbosSaldosYRegistraDebitoYCredito()
    {
        var origin = TestEntities.NewAccount("100000001", "cliente-1", balance: 1000m);
        var destination = TestEntities.NewAccount("100000002", "cliente-2", balance: 50m);
        _db.Seed(origin, destination);

        ThirdPartyTransferOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new ThirdPartyTransferRepository(context).TransferAsync(origin.Id, destination.Id, 300m, "cajero-1", Now);

        Assert.Equal(ThirdPartyTransferOutcome.Approved, outcome);
        await using var verify = _db.CreateContext();
        Assert.Equal(700m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == origin.Id)).Balance);
        Assert.Equal(350m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == destination.Id)).Balance);

        var movements = await verify.Transactions.OrderBy(t => t.Id).ToListAsync();
        Assert.Equal(2, movements.Count);
        Assert.All(movements, t =>
        {
            Assert.Equal(TransactionOperation.ThirdPartyTransfer, t.Operation);
            Assert.Equal(TransactionStatus.Approved, t.Status);
            Assert.Equal(300m, t.Amount);
            Assert.Equal("100000001", t.Origin);
            Assert.Equal("100000002", t.Beneficiary);
            Assert.Equal("cajero-1", t.ResponsibleUserId);
            Assert.Equal(Now, t.CreatedAt);
        });
        Assert.Equal(TransactionType.Debit, movements.Single(t => t.SavingsAccountId == origin.Id).Type);
        Assert.Equal(TransactionType.Credit, movements.Single(t => t.SavingsAccountId == destination.Id).Type);
    }

    [Fact]
    public async Task Terceros_FondosInsuficientes_RegistraRechazadaSinTocarLosSaldos()
    {
        var origin = TestEntities.NewAccount("100000001", "cliente-1", balance: 100m);
        var destination = TestEntities.NewAccount("100000002", "cliente-2", balance: 50m);
        _db.Seed(origin, destination);

        ThirdPartyTransferOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new ThirdPartyTransferRepository(context).TransferAsync(origin.Id, destination.Id, 300m, "cajero-1", Now);

        Assert.Equal(ThirdPartyTransferOutcome.InsufficientFunds, outcome);
        await using var verify = _db.CreateContext();
        Assert.Equal(100m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == origin.Id)).Balance);
        Assert.Equal(50m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == destination.Id)).Balance);

        var rejected = await verify.Transactions.SingleAsync();
        Assert.Equal(TransactionStatus.Rejected, rejected.Status);
        Assert.Equal(TransactionType.Debit, rejected.Type);
        Assert.Equal(origin.Id, rejected.SavingsAccountId);
    }

    [Fact]
    public async Task Terceros_CuentaDestinoCancelada_NoMueveNada()
    {
        var origin = TestEntities.NewAccount("100000001", "cliente-1", balance: 1000m);
        var destination = TestEntities.NewAccount("100000002", "cliente-2", status: SavingsAccountStatus.Cancelled);
        _db.Seed(origin, destination);

        ThirdPartyTransferOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new ThirdPartyTransferRepository(context).TransferAsync(origin.Id, destination.Id, 100m, "cajero-1", Now);

        Assert.Equal(ThirdPartyTransferOutcome.AccountNotAvailable, outcome);
        await using var verify = _db.CreateContext();
        Assert.Empty(await verify.Transactions.ToListAsync());
        Assert.Equal(1000m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == origin.Id)).Balance);
    }

    [Fact]
    public async Task Terceros_RegisterRejectedAsync_GuardaElIntentoConElNumeroDestinoIndicado()
    {
        var origin = TestEntities.NewAccount("100000001", "cliente-1");
        _db.Seed(origin);

        await using (var context = _db.CreateContext())
            await new ThirdPartyTransferRepository(context).RegisterRejectedAsync(origin.Id, "999999999", 50m, "cajero-1", Now);

        await using var verify = _db.CreateContext();
        var rejected = await verify.Transactions.SingleAsync();
        Assert.Equal(TransactionStatus.Rejected, rejected.Status);
        Assert.Equal("999999999", rejected.Beneficiary);
        Assert.Equal(1000m, (await verify.SavingsAccounts.SingleAsync()).Balance);
    }

    // ---------------- Transferencia entre cuentas propias (cliente) ----------------

    [Fact]
    public async Task Propias_Aprobada_MueveElSaldoEntreCuentasDelMismoUsuario()
    {
        var origin = TestEntities.NewAccount("100000001", "cliente-1", balance: 500m);
        var destination = TestEntities.NewAccount("100000002", "cliente-1", balance: 0m, type: AccountType.Secondary);
        _db.Seed(origin, destination);

        OwnTransferOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new OwnTransferRepository(context).TransferAsync(origin.Id, destination.Id, 200m, "cliente-1", Now);

        Assert.Equal(OwnTransferOutcome.Approved, outcome);
        await using var verify = _db.CreateContext();
        Assert.Equal(300m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == origin.Id)).Balance);
        Assert.Equal(200m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == destination.Id)).Balance);
        var movements = await verify.Transactions.ToListAsync();
        Assert.Equal(2, movements.Count);
        Assert.All(movements, t => Assert.Equal(TransactionOperation.OwnAccountsTransfer, t.Operation));
    }

    [Fact]
    public async Task Propias_CuentaDestinoDeOtroUsuario_NoSePermite()
    {
        var origin = TestEntities.NewAccount("100000001", "cliente-1", balance: 500m);
        var foreign = TestEntities.NewAccount("100000002", "cliente-2");
        _db.Seed(origin, foreign);

        OwnTransferOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new OwnTransferRepository(context).TransferAsync(origin.Id, foreign.Id, 100m, "cliente-1", Now);

        Assert.Equal(OwnTransferOutcome.AccountNotAvailable, outcome);
        await using var verify = _db.CreateContext();
        Assert.Equal(500m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == origin.Id)).Balance);
        Assert.Empty(await verify.Transactions.ToListAsync());
    }

    [Fact]
    public async Task Propias_FondosInsuficientes_RegistraRechazadaSinTocarSaldos()
    {
        var origin = TestEntities.NewAccount("100000001", "cliente-1", balance: 50m);
        var destination = TestEntities.NewAccount("100000002", "cliente-1", balance: 0m, type: AccountType.Secondary);
        _db.Seed(origin, destination);

        OwnTransferOutcome outcome;
        await using (var context = _db.CreateContext())
            outcome = await new OwnTransferRepository(context).TransferAsync(origin.Id, destination.Id, 200m, "cliente-1", Now);

        Assert.Equal(OwnTransferOutcome.InsufficientFunds, outcome);
        await using var verify = _db.CreateContext();
        Assert.Equal(50m, (await verify.SavingsAccounts.SingleAsync(a => a.Id == origin.Id)).Balance);
        Assert.Equal(TransactionStatus.Rejected, (await verify.Transactions.SingleAsync()).Status);
    }

    [Fact]
    public async Task Propias_GetActiveAccountsAsync_SoloActivasDelUsuarioConLaPrincipalPrimero()
    {
        _db.Seed(
            TestEntities.NewAccount("100000001", "cliente-1", balance: 900m, type: AccountType.Secondary),
            TestEntities.NewAccount("100000002", "cliente-1", balance: 100m, type: AccountType.Principal),
            TestEntities.NewAccount("100000003", "cliente-1", balance: 500m, type: AccountType.Secondary),
            TestEntities.NewAccount("100000004", "cliente-1", status: SavingsAccountStatus.Cancelled, type: AccountType.Secondary),
            TestEntities.NewAccount("100000005", "cliente-2"));
        await using var context = _db.CreateContext();

        IReadOnlyList<OwnTransferAccountDto> accounts = await new OwnTransferRepository(context).GetActiveAccountsAsync("cliente-1");

        Assert.Equal(new[] { "100000002", "100000001", "100000003" }, accounts.Select(a => a.Number).ToArray());
    }
}
