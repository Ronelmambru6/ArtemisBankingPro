using Microsoft.AspNetCore.Http;

namespace ArtemisBankingPro.Infrastructure.Shared.Logging;

/// <summary>Va después de la autenticación: agrega usuario, rol y endpoint a los logs de la solicitud.</summary>
public class LogContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        using (RequestLogContext.Push(context))
            await next(context);
    }
}
