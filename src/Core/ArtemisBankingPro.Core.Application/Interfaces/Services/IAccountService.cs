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
}
