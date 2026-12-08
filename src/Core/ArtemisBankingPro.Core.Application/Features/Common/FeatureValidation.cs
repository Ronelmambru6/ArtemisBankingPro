using FluentValidation;

namespace ArtemisBankingPro.Core.Application.Features.Common;

/// <summary>
/// Ejecuta los validadores dentro del handler. Si el #10 ya registra un ValidationBehavior,
/// la validación ocurre antes y esto no cambia nada; si no existe, los validadores igual se aplican.
/// </summary>
public static class FeatureValidation
{
    public static async Task<FeatureResult<T>?> ValidateAsync<TRequest, T>(
        IEnumerable<IValidator<TRequest>> validators, TRequest request, CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            errors.AddRange(result.Errors.Select(e => e.ErrorMessage));
        }

        return errors.Count == 0
            ? null
            : FeatureResult<T>.Fail(FeatureErrorType.BadRequest, errors[0], errors.Distinct().ToList());
    }
}
