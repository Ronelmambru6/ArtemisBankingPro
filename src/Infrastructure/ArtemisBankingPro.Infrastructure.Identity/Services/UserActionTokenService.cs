using System.Security.Cryptography;
using System.Text;
using ArtemisBankingPro.Infrastructure.Identity.Contexts;
using ArtemisBankingPro.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Identity.Services;

public enum TokenValidationStatus
{
    Valid,
    Invalid,
    Expired,
    Used
}

public record TokenValidationResult(TokenValidationStatus Status, UserActionToken? Token);

/// <summary>
/// Tokens de un solo uso para activación (#6) y restablecimiento de contraseña (#7).
/// Distingue token inválido, vencido y ya utilizado, como pide el documento.
/// </summary>
public class UserActionTokenService(IdentityContext context)
{
    /// <summary>
    /// Crea un token nuevo, invalida los pendientes del mismo tipo para ese usuario
    /// y devuelve el token en texto plano (para el enlace). No llama a SaveChanges.
    /// </summary>
    public async Task<string> CreateAsync(string userId, UserTokenType type, TimeSpan? lifetime = null)
    {
        var now = DateTime.Now;

        var pending = await context.UserActionTokens
            .Where(t => t.UserId == userId && t.Type == type && t.UsedAt == null && t.RevokedAt == null)
            .ToListAsync();
        foreach (var old in pending)
            old.RevokedAt = now;

        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

        context.UserActionTokens.Add(new UserActionToken
        {
            UserId = userId,
            Type = type,
            TokenHash = Hash(token),
            CreatedAt = now,
            ExpiresAt = lifetime is null ? null : now.Add(lifetime.Value)
        });

        return token;
    }

    /// <summary>Busca y valida el token. Orden: inválido → utilizado → vencido.</summary>
    public async Task<TokenValidationResult> ValidateAsync(string? token, UserTokenType type)
    {
        if (string.IsNullOrWhiteSpace(token))
            return new(TokenValidationStatus.Invalid, null);

        var hash = Hash(token);
        var entity = await context.UserActionTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.Type == type);

        if (entity is null || entity.RevokedAt is not null)
            return new(TokenValidationStatus.Invalid, entity);

        if (entity.UsedAt is not null)
            return new(TokenValidationStatus.Used, entity);

        if (entity.ExpiresAt is not null && entity.ExpiresAt <= DateTime.Now)
            return new(TokenValidationStatus.Expired, entity);

        return new(TokenValidationStatus.Valid, entity);
    }

    /// <summary>Marca el token como utilizado. No llama a SaveChanges.</summary>
    public static void MarkAsUsed(UserActionToken token) => token.UsedAt = DateTime.Now;

    /// <summary>Invalida el token sin usarlo. No llama a SaveChanges.</summary>
    public static void Revoke(UserActionToken token) => token.RevokedAt = DateTime.Now;

    public Task SaveChangesAsync() => context.SaveChangesAsync();

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
