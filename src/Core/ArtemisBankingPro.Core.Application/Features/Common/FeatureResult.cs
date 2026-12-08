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

    public static FeatureResult<T> Ok(T data) => new() { Data = data };
    public static FeatureResult<T> Fail(FeatureErrorType type, string error, IReadOnlyList<string>? errors = null) =>
        new() { ErrorType = type, Error = error, Errors = errors ?? [error] };
}

/// <summary>Para comandos sin datos de respuesta (204 No Content).</summary>
public readonly record struct NoData;
