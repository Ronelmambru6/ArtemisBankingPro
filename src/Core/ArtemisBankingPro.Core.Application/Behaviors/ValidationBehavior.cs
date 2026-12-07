using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Behaviors;

/// <summary>
/// Valida con FluentValidation cada Command/Query antes de ejecutar su handler.
/// Si hay errores lanza ValidationException, que el Global Exception Handler responde como 400.
/// Solo valida la estructura de la solicitud; las reglas con acceso a datos van en los servicios.
/// </summary>
public class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);
            var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, cancellationToken)));
            var failures = results.SelectMany(r => r.Errors).Where(f => f is not null).ToList();

            if (failures.Count != 0)
                throw new ValidationException(failures);
        }

        return await next();
    }
}
