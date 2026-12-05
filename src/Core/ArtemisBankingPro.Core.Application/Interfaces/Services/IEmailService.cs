using ArtemisBankingPro.Core.Application.Dtos.Email;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IEmailService
{
    /// <summary>
    /// Envía un correo. Lanza excepción si falla: cada llamador decide si eso
    /// revierte su operación (p. ej. Hermes Pay NO debe revertir un pago aprobado).
    /// </summary>
    Task SendAsync(EmailRequestDto request, CancellationToken cancellationToken = default);
}
