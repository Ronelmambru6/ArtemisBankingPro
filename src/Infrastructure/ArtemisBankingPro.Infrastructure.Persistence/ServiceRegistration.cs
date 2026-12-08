using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using ArtemisBankingPro.Infrastructure.Persistence.Repositories;
using ArtemisBankingPro.Infrastructure.Persistence.Seeds;
using ArtemisBankingPro.Infrastructure.Persistence.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArtemisBankingPro.Infrastructure.Persistence;

public static class ServiceRegistration
{
    public static IServiceCollection AddPersistenceLayer(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Falta la cadena de conexión 'DefaultConnection'. Configúrala con dotnet user-secrets.");

        services.AddDbContext<ApplicationContext>(options =>
            options.UseSqlServer(connectionString,
                sql => sql.MigrationsAssembly(typeof(ApplicationContext).Assembly.FullName)));

        // Repositorios: genérico para cualquier entidad + uno específico por módulo.
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<ISavingsAccountRepository, SavingsAccountRepository>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<ICreditCardRepository, CreditCardRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IBeneficiaryRepository, BeneficiaryRepository>();
        services.AddScoped<ICommerceRepository, CommerceRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IProductNumberGenerator, ProductNumberGenerator>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IClientProductRepository, ClientProductRepository>();
        services.AddScoped<IPrincipalAccountRepository, PrincipalAccountRepository>();
        services.AddScoped<ISavingsAccountManagementRepository, SavingsAccountManagementRepository>();
        services.AddScoped<IOwnTransferRepository, OwnTransferRepository>();
        services.AddScoped<ICreditCardManagementRepository, CreditCardManagementRepository>();
        services.AddScoped<ICashierRepository, CashierRepository>();
        services.AddScoped<IThirdPartyTransferRepository, ThirdPartyTransferRepository>();
        services.AddScoped<ICashAdvanceRepository, CashAdvanceRepository>();
        services.AddScoped<ILoanManagementRepository, LoanManagementRepository>();
        services.AddScoped<IApiLoanRepository, ApiLoanRepository>();
        services.AddScoped<IApiCommerceRepository, ApiCommerceRepository>();
<<<<<<< HEAD
=======
        services.AddScoped<IHermesPayRepository, HermesPayRepository>();
        services.AddScoped<ICommerceUserRepository, CommerceUserRepository>();
>>>>>>> cba396594c31cad6d2ae6609084a0bb84a987527

        return services;
    }

    /// <summary>Crea los datos iniciales del dominio. Llamar después de RunIdentitySeedsAsync.</summary>
    public static async Task RunPersistenceSeedsAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationContext>();

        // Crea o actualiza la base de datos del dominio con las migraciones del proyecto.
        await context.Database.MigrateAsync();

        await DefaultDataSeeder.SeedAsync(context);
    }
}
