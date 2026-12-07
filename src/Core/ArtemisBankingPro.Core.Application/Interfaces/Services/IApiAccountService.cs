namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

/// <summary>
/// Autenticación y administración de cuentas de la Web API (JWT). Las reglas incumplidas se informan
/// con excepciones (Unauthorized 401, Forbidden 403, Business 400) que maneja el Global Exception Handler.
/// </summary>
public interface IApiAccountService
{
    /// <summary>Valida credenciales, estado y rol (Administrador o Comercio) y devuelve el JWT.</summary>
    Task<string> LoginAsync(string userName, string password);

    /// <summary>Activa la cuenta asociada al token de confirmación y marca el token como utilizado.</summary>
    Task ConfirmAccountAsync(string token);

    /// <summary>Inactiva temporalmente la cuenta, genera el token y lo envía en el cuerpo del correo.</summary>
    Task RequestPasswordResetTokenAsync(string userName);

    /// <summary>Valida el token, cambia la contraseña, marca el token como utilizado y reactiva la cuenta.</summary>
    Task ResetPasswordAsync(string userId, string token, string password);
}
