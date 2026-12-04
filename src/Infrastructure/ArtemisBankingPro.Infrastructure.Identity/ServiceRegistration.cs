using ArtemisBankingPro.Core.Domain.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArtemisBankingPro.Infrastructure.Identity;

public static class ServiceRegistration
{
    public static IServiceCollection AddIdentityLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .Validate(s => s.Key.Length >= 32,
                "JwtSettings:Key debe tener al menos 32 caracteres.")
            .Validate(s => !string.IsNullOrWhiteSpace(s.Issuer) && !string.IsNullOrWhiteSpace(s.Audience),
                "JwtSettings:Issuer y JwtSettings:Audience son requeridos.")
            .Validate(s => s.DurationInMinutes > 0,
                "JwtSettings:DurationInMinutes debe ser mayor que cero.")
            .ValidateOnStart();

        return services;
    }
}
