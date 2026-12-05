namespace ArtemisBankingPro.Infrastructure.Identity.Entities;

/// <summary>
/// Token de un solo uso (activación de cuenta o restablecimiento de contraseña).
/// Se guarda solo el hash SHA-256; el token en texto plano viaja únicamente en el enlace del correo.
/// </summary>
public class UserActionToken
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public AppUser User { get; set; } = null!;

    public UserTokenType Type { get; set; }
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Null = no vence (activación). Restablecimiento: CreatedAt + 30 min.</summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>Fecha en que se usó. Si tiene valor, el token ya no sirve.</summary>
    public DateTime? UsedAt { get; set; }

    /// <summary>Fecha en que se invalidó sin usarse (p. ej. se pidió un nuevo restablecimiento).</summary>
    public DateTime? RevokedAt { get; set; }
}
