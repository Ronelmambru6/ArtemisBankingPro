using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Serilog.Context;
using Serilog.Core.Enrichers;

namespace ArtemisBankingPro.Infrastructure.Shared.Logging;

/// <summary>Datos de la solicitud que acompañan a cada línea del log.</summary>
public static class RequestLogContext
{
    public const string CorrelationIdHeader = "X-Correlation-ID";
    public const string CorrelationIdItem = "CorrelationId";

    public static string GetUserName(HttpContext context) =>
        context.User.Identity is { IsAuthenticated: true, Name: { Length: > 0 } name } ? name : "anonimo";

    public static string GetUserRole(HttpContext context)
    {
        var roles = context.User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray();
        return roles.Length == 0 ? "-" : string.Join(',', roles);
    }

    /// <summary>Acción ejecutada. Usa solo la ruta: la query string puede llevar tokens.</summary>
    public static string GetEndpoint(HttpContext context) =>
        context.GetEndpoint()?.DisplayName ?? $"{context.Request.Method} {context.Request.Path}";

    public static string GetCorrelationId(HttpContext context) =>
        context.Items[CorrelationIdItem] as string ?? context.TraceIdentifier;

    /// <summary>Agrega usuario, rol y endpoint a todos los logs escritos mientras no se libere.</summary>
    public static IDisposable Push(HttpContext context) =>
        LogContext.Push(
            new PropertyEnricher("UserName", GetUserName(context)),
            new PropertyEnricher("UserRole", GetUserRole(context)),
            new PropertyEnricher("Endpoint", GetEndpoint(context)));
}
