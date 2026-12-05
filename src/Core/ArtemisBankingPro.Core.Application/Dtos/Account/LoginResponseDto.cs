namespace ArtemisBankingPro.Core.Application.Dtos.Account;

public class LoginResponseDto
{
    public bool Success { get; set; }
    public string? Error { get; set; }

    public string? UserId { get; set; }
    public string? UserName { get; set; }

    /// <summary>Rol web del usuario: Administrador, Cajero o Cliente.</summary>
    public string? Role { get; set; }

    public static LoginResponseDto Fail(string error) => new() { Success = false, Error = error };
}
