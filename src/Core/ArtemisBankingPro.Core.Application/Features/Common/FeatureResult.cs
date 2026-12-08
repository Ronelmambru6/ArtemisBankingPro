namespace ArtemisBankingPro.Core.Application.Features.Common;

public enum FeatureErrorType
{
    None,
    BadRequest,
    NotFound,
    Conflict,
    Forbidden
}

/// <summary>Resultado de un Command/Query. El controlador lo traduce al código HTTP correspondiente.</summary>
public class FeatureResult<T>
{
    public bool Success => ErrorType == FeatureErrorType.None;
    public T? Data { get; init; }
    public FeatureErrorType ErrorType { get; init; }
    public string? Error { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];

    /// <summary>Cuerpo propio de la respuesta de error (p. ej. el 409 de alto riesgo del préstamo).</summary>
    public object? ErrorDetails { get; init; }

    public static FeatureResult<T> Ok(T data) => new() { Data = data };
    public static FeatureResult<T> Fail(FeatureErrorType type, string error, IReadOnlyList<string>? errors = null) =>
        new() { ErrorType = type, Error = error, Errors = errors ?? [error] };
    public static FeatureResult<T> FailWithDetails(FeatureErrorType type, string error, object details) =>
        new() { ErrorType = type, Error = error, Errors = [error], ErrorDetails = details };
}

/// <summary>Para comandos sin datos de respuesta (204 No Content).</summary>
public readonly record struct NoData;
