using ArtemisBankingPro.Core.Domain.Constants;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Seeds;

/// <summary>
/// Datos iniciales del dominio para los usuarios de seeding:
/// cuenta principal del cliente y del comercio, y el comercio demo.
/// Es idempotente: no duplica si ya existen.
/// </summary>
public static class DefaultDataSeeder
{
    public static async Task SeedAsync(ApplicationContext context)
    {
        if (!await context.Commerces.AnyAsync(c => c.UserId == DefaultUserIds.Commerce))
        {
            context.Commerces.Add(new Commerce
            {
                Name = "Tienda Demo",
                Description = "Comercio de prueba para pagos Hermes Pay",
                Email = "contacto@tiendademo.com",
                PhoneNumber = "8095551234",
                Rnc = "101999999",
                IsActive = true,
                UserId = DefaultUserIds.Commerce,
                CreatedByUserId = DefaultUserIds.Admin
            });
        }

        await AddPrincipalAccountAsync(context, DefaultUserIds.Client, "100000001", 10_000m);
        await AddPrincipalAccountAsync(context, DefaultUserIds.Commerce, "100000002", 0m);

        await context.SaveChangesAsync();
    }

    private static async Task AddPrincipalAccountAsync(ApplicationContext context, string userId, string number, decimal initialBalance)
    {
        var exists = await context.SavingsAccounts
            .AnyAsync(a => a.UserId == userId && a.Type == AccountType.Principal);
        if (exists) return;

        var account = new SavingsAccount
        {
            Number = number,
            UserId = userId,
            Balance = initialBalance,
            Type = AccountType.Principal,
            Status = SavingsAccountStatus.Active,
            AssignedByUserId = DefaultUserIds.Admin
        };

        // Todo balance inicial mayor que cero se registra como CRÉDITO en el historial.
        if (initialBalance > 0)
        {
            account.Transactions.Add(new Transaction
            {
                Amount = initialBalance,
                Type = TransactionType.Credit,
                Status = TransactionStatus.Approved,
                Operation = TransactionOperation.InitialBalance,
                Origin = "BALANCE INICIAL",
                Beneficiary = number,
                ResponsibleUserId = DefaultUserIds.Admin
            });
        }

        context.SavingsAccounts.Add(account);
    }
}
