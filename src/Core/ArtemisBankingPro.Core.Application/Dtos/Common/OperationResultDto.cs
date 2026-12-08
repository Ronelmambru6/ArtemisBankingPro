namespace ArtemisBankingPro.Core.Application.Dtos.Common;

/// <summary>
/// Resultado de una operación. Success = la operación principal se aplicó.
/// Error puede venir con Success = true como advertencia (p. ej. el usuario se creó pero el correo falló).
/// </summary>
public class OperationResultDto
{
    public bool Success { get; init; }
    public string? Message { get; init; }
    public string? Error { get; init; }

    public static OperationResultDto Ok(string? message = null) => new() { Success = true, Message = message };
    public static OperationResultDto Fail(string error) => new() { Success = false, Error = error };
}

public class OperationResultDto<T> : OperationResultDto
{
    public T? Data { get; init; }

    public static OperationResultDto<T> Ok(T data, string? message = null) =>
        new() { Success = true, Data = data, Message = message };

    public static new OperationResultDto<T> Fail(string error) => new() { Success = false, Error = error };
}
