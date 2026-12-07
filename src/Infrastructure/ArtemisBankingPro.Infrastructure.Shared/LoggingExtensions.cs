using ArtemisBankingPro.Infrastructure.Shared.ExceptionHandling;
using ArtemisBankingPro.Infrastructure.Shared.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace ArtemisBankingPro.Infrastructure.Shared;

/// <summary>Serilog y manejo global de excepciones, compartidos por la Web App y la Web API.</summary>
public static class LoggingExtensions
{
    // Fecha/hora, nivel, correlación, usuario, rol, endpoint, mensaje (resultado) y errores.
    private const string OutputTemplate =
        "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] [{CorrelationId}] [{UserName}|{UserRole}] [{Endpoint}] {Message:lj}{NewLine}{Exception}";

    /// <summary>Configura Serilog: consola y archivo diario en logs/{aplicación}-AAAAMMDD.log.</summary>
    public static IHostBuilder UseAbpSerilog(this IHostBuilder host, string applicationName) =>
        host.UseSerilog((_, configuration) => configuration
            .MinimumLevel.Information()
            // Los componentes del framework y EF Core pueden registrar SQL y parámetros: solo advertencias.
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            // Valores por defecto: solo se usan si el contexto de la solicitud no aportó el dato.
            .Enrich.WithProperty("CorrelationId", "-")
            .Enrich.WithProperty("UserName", "sistema")
            .Enrich.WithProperty("UserRole", "-")
            .Enrich.WithProperty("Endpoint", "-")
            .Enrich.WithProperty("Application", applicationName)
            .WriteTo.Console(outputTemplate: OutputTemplate)
            .WriteTo.File(
                path: $"logs/{applicationName}-.log",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                outputTemplate: OutputTemplate));

    /// <summary>Registra el Global Exception Handler y las respuestas Problem Details (RFC 7807).</summary>
    public static IServiceCollection AddGlobalExceptionHandler(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Instance ??= $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
                context.ProblemDetails.Extensions["correlationId"] = RequestLogContext.GetCorrelationId(context.HttpContext);
            });
        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }

    /// <summary>
    /// Va al inicio del pipeline: correlación, manejo de excepciones, respuestas de error de estado
    /// (404, etc.) en Problem Details y registro de cada solicitud con su resultado.
    /// </summary>
    public static IApplicationBuilder UseGlobalErrorHandling(this IApplicationBuilder app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} respondió {StatusCode} en {Elapsed:0.0} ms";
            // Si hubo excepción, la registra el GlobalExceptionHandler (evita duplicarla).
            options.GetLevel = (context, _, exception) =>
                exception is not null ? LogEventLevel.Verbose
                : context.Response.StatusCode >= 500 ? LogEventLevel.Error
                : LogEventLevel.Information;
            options.EnrichDiagnosticContext = (diagnosticContext, context) =>
            {
                diagnosticContext.Set("UserName", RequestLogContext.GetUserName(context));
                diagnosticContext.Set("UserRole", RequestLogContext.GetUserRole(context));
                diagnosticContext.Set("Endpoint", RequestLogContext.GetEndpoint(context));
            };
        });

        return app;
    }

    /// <summary>Va después de UseAuthentication: agrega usuario, rol y endpoint a los logs de la solicitud.</summary>
    public static IApplicationBuilder UseLogEnrichment(this IApplicationBuilder app) =>
        app.UseMiddleware<LogContextMiddleware>();
}
