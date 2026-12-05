namespace ArtemisBankingPro.Core.Application.Dtos.Common;

/// <summary>Resultado simple de una operación: éxito con mensaje o error con su mensaje.</summary>
public class OperationResultDto
{
    public bool Success { get; init; }
    public string? Message { get; init; }
    public string? Error { get; init; }

    public static OperationResultDto Ok(string? message = null) => new() { Success = true, Message = message };
    public static OperationResultDto Fail(string error) => new() { Success = false, Error = error };
}
