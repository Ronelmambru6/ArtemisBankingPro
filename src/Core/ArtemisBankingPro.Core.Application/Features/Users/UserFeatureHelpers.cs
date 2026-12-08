using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Features.Common;

namespace ArtemisBankingPro.Core.Application.Features.Users;

internal static class UserFeatureHelpers
{
    public static readonly string[] WebRoles = ["Administrador", "Cajero", "Cliente"];

    /// <summary>"cliente" → "Cliente". Null si no es un rol web válido.</summary>
    public static string? NormalizeWebRole(string? role) =>
        WebRoles.FirstOrDefault(r => string.Equals(r, role?.Trim(), StringComparison.OrdinalIgnoreCase));

    public static FeatureResult<T> ConflictOnCreate<T>(UserConflict conflict) => conflict switch
    {
        UserConflict.Identification => FeatureResult<T>.Fail(FeatureErrorType.Conflict, "Ya existe un usuario registrado con esta cédula."),
        UserConflict.Email => FeatureResult<T>.Fail(FeatureErrorType.Conflict, "Ya existe un usuario registrado con este correo electrónico."),
        _ => FeatureResult<T>.Fail(FeatureErrorType.Conflict, "Ya existe un usuario registrado con este nombre de usuario.")
    };

    public static FeatureResult<T> ConflictOnUpdate<T>(UserConflict conflict) => conflict switch
    {
        UserConflict.Identification => FeatureResult<T>.Fail(FeatureErrorType.Conflict, "Ya existe otro usuario registrado con esta cédula."),
        UserConflict.Email => FeatureResult<T>.Fail(FeatureErrorType.Conflict, "Ya existe otro usuario registrado con este correo electrónico."),
        _ => FeatureResult<T>.Fail(FeatureErrorType.Conflict, "Ya existe otro usuario registrado con este nombre de usuario.")
    };

    /// <summary>Desde la API el correo lleva el token en el cuerpo, no un enlace.</summary>
    public static EmailRequestDto ActivationTokenEmail(string email, string fullName, string token) => new()
    {
        To = email,
        Subject = "Token de activación de cuenta",
        Body = $"""
            <p>Hola {WebUtility.HtmlEncode(fullName)},</p>
            <p>Su cuenta ha sido creada correctamente en Artemis Banking.</p>
            <p>Utilice el siguiente token para activar su cuenta desde el endpoint correspondiente:</p>
            <p><code>{WebUtility.HtmlEncode(token)}</code></p>
            <p>Si usted no esperaba la creación de esta cuenta, ignore este mensaje.</p>
            """
    };

    public static UserResponse ToResponse(UserDto u) => new()
    {
        Id = u.Id,
        UserName = u.UserName,
        Identification = u.Identification,
        FirstName = u.FirstName,
        LastName = u.LastName,
        Email = u.Email,
        Role = u.Role,
        IsActive = u.IsActive
    };
}
