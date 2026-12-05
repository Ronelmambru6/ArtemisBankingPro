using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Settings;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ArtemisBankingPro.Infrastructure.Shared.Services;

public class EmailService(IOptions<MailSettings> options, ILogger<EmailService> logger) : IEmailService
{
    private readonly MailSettings _settings = options.Value;

    public async Task SendAsync(EmailRequestDto request, CancellationToken cancellationToken = default)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.DisplayName, _settings.EmailFrom));
        message.To.Add(MailboxAddress.Parse(request.To));
        message.Subject = request.Subject;
        message.Body = new BodyBuilder { HtmlBody = request.Body }.ToMessageBody();

        try
        {
            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, SecureSocketOptions.Auto, cancellationToken);

            if (!string.IsNullOrWhiteSpace(_settings.SmtpUser))
                await smtp.AuthenticateAsync(_settings.SmtpUser, _settings.SmtpPass, cancellationToken);

            await smtp.SendAsync(message, cancellationToken);
            await smtp.DisconnectAsync(true, cancellationToken);

            logger.LogInformation("Correo enviado: {Subject}", request.Subject);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al enviar el correo: {Subject}", request.Subject);
            throw;
        }
    }
}
