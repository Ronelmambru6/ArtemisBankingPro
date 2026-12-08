using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Settings;
using ArtemisBankingPro.Infrastructure.Shared.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArtemisBankingPro.Infrastructure.Shared;

public static class ServiceRegistration
{
    public static IServiceCollection AddSharedLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MailSettings>()
            .Bind(configuration.GetSection(MailSettings.SectionName))
            .Validate(s => !string.IsNullOrWhiteSpace(s.EmailFrom) && !string.IsNullOrWhiteSpace(s.SmtpHost),
                "MailSettings:EmailFrom y MailSettings:SmtpHost son requeridos.")
            .Validate(s => s.SmtpPort > 0, "MailSettings:SmtpPort debe ser mayor que cero.")
            .ValidateOnStart();

        services.AddTransient<IEmailService, EmailService>();

        return services;
    }
}
