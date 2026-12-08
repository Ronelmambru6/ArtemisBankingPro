using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Settings;
using ArtemisBankingPro.Infrastructure.Identity.Contexts;
using ArtemisBankingPro.Infrastructure.Identity.Entities;
using ArtemisBankingPro.Infrastructure.Identity.Seeds;
using ArtemisBankingPro.Infrastructure.Identity.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArtemisBankingPro.Infrastructure.Identity;

public static class ServiceRegistration
{
    /// <summary>Web App (MVC): Identity completo con autenticación por cookies.</summary>
    public static IServiceCollection AddIdentityLayerForWebApp(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityContext(configuration);

        services.AddIdentity<AppUser, IdentityRole>(ConfigureIdentityOptions)
            .AddEntityFrameworkStores<IdentityContext>()
            .AddErrorDescriber<SpanishIdentityErrorDescriber>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Login";
            options.LogoutPath = "/Login/Logout";
            options.AccessDeniedPath = "/Home/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
            options.SlidingExpiration = true;

            // No autenticado en ruta protegida → Login; el Login muestra el mensaje del documento.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.Redirect("/Login?unauthorized=true");
                return Task.CompletedTask;
            };
        });

        services.AddScoped<UserActionTokenService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IUserService, UserService>();

        return services;
    }

    /// <summary>Web API: Identity sin cookies (la autenticación JWT se agrega en el issue #10).</summary>
    public static IServiceCollection AddIdentityLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityContext(configuration);
        services.AddDataProtection();

        services.AddIdentityCore<AppUser>(ConfigureIdentityOptions)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<IdentityContext>()
            .AddErrorDescriber<SpanishIdentityErrorDescriber>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services.AddScoped<UserActionTokenService>();
        services.AddScoped<JwtTokenService>();
        services.AddScoped<IApiAccountService, ApiAccountService>();
        services.AddScoped<IUserService, UserService>();

        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .Validate(s => s.Key.Length >= 32,
                "JwtSettings:Key debe tener al menos 32 caracteres.")
            .Validate(s => !string.IsNullOrWhiteSpace(s.Issuer) && !string.IsNullOrWhiteSpace(s.Audience),
                "JwtSettings:Issuer y JwtSettings:Audience son requeridos.")
            .Validate(s => s.DurationInMinutes > 0,
                "JwtSettings:DurationInMinutes debe ser mayor que cero.")
            .ValidateOnStart();

        // Autenticación JWT Bearer: la validación y las respuestas 401/403 se configuran en ConfigureJwtBearerOptions.
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.ConfigureOptions<ConfigureJwtBearerOptions>();

        return services;
    }

    /// <summary>Crea roles y usuarios de prueba. Llamar al iniciar la aplicación.</summary>
    public static async Task RunIdentitySeedsAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();

        // Crea o actualiza la base de datos de Identity con las migraciones del proyecto.
        await scope.ServiceProvider.GetRequiredService<IdentityContext>().Database.MigrateAsync();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        await IdentitySeeder.SeedAsync(userManager, roleManager);
    }

    private static void AddIdentityContext(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("IdentityConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Falta la cadena de conexión 'IdentityConnection'. Configúrala con dotnet user-secrets.");

        services.AddDbContext<IdentityContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(IdentityContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", IdentityContext.Schema);
            }));
    }

    private static void ConfigureIdentityOptions(IdentityOptions options)
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false; // La activación se controla con AppUser.IsActive
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;
    }
}
