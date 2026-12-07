using ArtemisBankingPro.Core.Application.Exceptions;
using ArtemisBankingPro.Infrastructure.Shared.Logging;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Infrastructure.Shared.ExceptionHandling;

/// <summary>
/// Maneja de forma centralizada todas las excepciones de la Web App y la Web API
/// y responde con Problem Details (RFC 7807). Los errores no controlados se registran
/// en el log antes de responder y nunca exponen detalles internos.
/// </summary>
public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    private const string UnexpectedErrorMessage = "Ocurrió un error inesperado. Intente nuevamente más tarde.";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // El usuario, rol y endpoint se vuelven a agregar: el contexto de logs de la solicitud ya se cerró.
        using (RequestLogContext.Push(httpContext))
        {
            var problem = exception switch
            {
                ValidationException validation => BuildValidationProblem(validation),
                UnauthorizedException unauthorized => Create(StatusCodes.Status401Unauthorized, "No autenticado", unauthorized.Message),
                ForbiddenException forbidden => Create(StatusCodes.Status403Forbidden, "Acceso denegado", forbidden.Message),
                NotFoundException notFound => Create(StatusCodes.Status404NotFound, "Recurso no encontrado", notFound.Message),
                ConflictException conflict => Create(StatusCodes.Status409Conflict, "Conflicto con el estado actual", conflict.Message),
                BusinessException business => Create(StatusCodes.Status400BadRequest, "Regla de negocio incumplida", business.Message),
                _ => Create(StatusCodes.Status500InternalServerError, "Error interno del servidor", UnexpectedErrorMessage)
            };

            if (problem.Status >= StatusCodes.Status500InternalServerError)
                logger.LogError(exception, "Error no controlado en {Method} {Path}",
                    httpContext.Request.Method, httpContext.Request.Path);
            else
                logger.LogWarning("{Title}: {Detail} ({Method} {Path})",
                    problem.Title, problem.Detail, httpContext.Request.Method, httpContext.Request.Path);

            httpContext.Response.StatusCode = problem.Status!.Value;

            var written = await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem,
                Exception = exception
            });

            if (!written)
                await httpContext.Response.WriteAsJsonAsync(problem, options: null,
                    contentType: "application/problem+json", cancellationToken: cancellationToken);
        }

        return true;
    }

    private static ProblemDetails Create(int status, string title, string detail) => new()
    {
        Status = status,
        Title = title,
        Detail = detail,
        Type = TypeFor(status)
    };

    private static ProblemDetails BuildValidationProblem(ValidationException exception)
    {
        var problem = Create(StatusCodes.Status400BadRequest, "Error de validación", "Uno o más campos no son válidos.");
        problem.Extensions["errors"] = exception.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        return problem;
    }

    private static string TypeFor(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "https://tools.ietf.org/html/rfc9110#section-15.5.1",
        StatusCodes.Status401Unauthorized => "https://tools.ietf.org/html/rfc9110#section-15.5.2",
        StatusCodes.Status403Forbidden => "https://tools.ietf.org/html/rfc9110#section-15.5.4",
        StatusCodes.Status404NotFound => "https://tools.ietf.org/html/rfc9110#section-15.5.5",
        StatusCodes.Status409Conflict => "https://tools.ietf.org/html/rfc9110#section-15.5.10",
        _ => "https://tools.ietf.org/html/rfc9110#section-15.6.1"
    };
}
