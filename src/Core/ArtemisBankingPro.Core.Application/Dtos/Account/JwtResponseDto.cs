namespace ArtemisBankingPro.Core.Application.Dtos.Account;

/// <summary>Respuesta del login de la API: { "jwt": "..." }.</summary>
public class JwtResponseDto
{
    public string Jwt { get; set; } = string.Empty;
}
