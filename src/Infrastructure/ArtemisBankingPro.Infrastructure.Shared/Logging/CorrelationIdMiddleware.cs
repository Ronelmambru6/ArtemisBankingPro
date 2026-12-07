using Microsoft.AspNetCore.Http;
using Serilog.Context;

namespace ArtemisBankingPro.Infrastructure.Shared.Logging;

/// <summary>
/// Asigna un identificador de correlación a cada solicitud (lo recibe en X-Correlation-ID
/// o lo genera), lo devuelve en la respuesta y lo agrega a todos los logs.
/// </summary>
public class CorrelationIdMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[RequestLogContext.CorrelationIdHeader].FirstOrDefault();
        if (!IsValid(correlationId))
            correlationId = Guid.NewGuid().ToString("N");

        context.Items[RequestLogContext.CorrelationIdItem] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[RequestLogContext.CorrelationIdHeader] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
            await next(context);
    }

    // El valor viene del cliente: solo se acepta algo corto y sin caracteres especiales (evita inyección en logs).
    private static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= 64
        && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
