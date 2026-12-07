using ArtemisBankingPro.Core.Application.Dtos.Account;
using ArtemisBankingPro.Core.Application.Dtos.Common;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IAccountService
{
    /// <summary>Valida credenciales, estado y rol, e inicia la sesión por cookie en la Web App.</summary>
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request);

    Task LogoutAsync();

    /// <summary>Desactiva la cuenta, genera el token (30 min) y envía el enlace por correo.</summary>
    Task<OperationResultDto> ForgotPasswordAsync(ForgotPasswordRequestDto request);

    /// <summary>Verifica que el token de restablecimiento exista, no esté vencido ni utilizado.</summary>
    Task<OperationResultDto> ValidateResetPasswordTokenAsync(string token);

    /// <summary>Cambia la contraseña, marca el token como utilizado y reactiva la cuenta.</summary>
    Task<OperationResultDto> ResetPasswordAsync(ResetPasswordRequestDto request);

    /// <summary>
    /// Genera el token de activación (único, de un solo uso y asociado al usuario) y envía el enlace
    /// por correo. Se invoca al crear un usuario. <paramref name="activationUrl"/> es la URL absoluta de
    /// la acción de activación; el servicio le agrega ?token=...
    /// </summary>
    Task<OperationResultDto> SendActivationEmailAsync(string userId, string activationUrl);

    /// <summary>Valida el token de activación, activa la cuenta y lo marca como utilizado.</summary>
    Task<OperationResultDto> ActivateAccountAsync(string token);
}
