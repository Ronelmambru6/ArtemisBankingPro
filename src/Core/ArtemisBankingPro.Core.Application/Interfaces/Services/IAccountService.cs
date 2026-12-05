using ArtemisBankingPro.Core.Application.Dtos.Account;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IAccountService
{
    /// <summary>Valida credenciales, estado y rol, e inicia la sesión por cookie en la Web App.</summary>
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request);

    Task LogoutAsync();
}
