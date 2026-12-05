namespace ArtemisBankingPro.Core.Application.Dtos.Account;

public class ForgotPasswordRequestDto
{
    public string UserName { get; set; } = string.Empty;

    /// <summary>URL absoluta de la pantalla de nueva contraseña; el servicio le agrega ?token=...</summary>
    public string ResetPasswordUrl { get; set; } = string.Empty;
}
