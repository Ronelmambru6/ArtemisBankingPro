using ArtemisBankingPro.Core.Application.Dtos.Account;
using ArtemisBankingPro.Core.Application.Features.Account.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ArtemisBankingPro.WebApi.Controllers;

/// <summary>Login y administración inicial de cuentas. Ningún endpoint de este módulo requiere JWT.</summary>
[Route("account")]
[AllowAnonymous]
[SwaggerTag("Login, confirmación de cuenta y restablecimiento de contraseña")]
public class AccountController : BaseApiController
{
    [HttpPost("login")]
    [SwaggerOperation(
        Summary = "Iniciar sesión",
        Description = "Autentica a un usuario Administrador o Comercio activo y devuelve su token JWT.")]
    [ProducesResponseType(typeof(JwtResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login([FromBody] LoginCommand command) =>
        Ok(await Mediator.Send(command));

    [HttpPost("confirm")]
    [SwaggerOperation(
        Summary = "Confirmar cuenta",
        Description = "Activa la cuenta del usuario con el token de confirmación enviado a su correo.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Confirm([FromBody] ConfirmAccountCommand command)
    {
        await Mediator.Send(command);
        return NoContent();
    }

    [HttpPost("get-reset-token")]
    [SwaggerOperation(
        Summary = "Obtener token para restablecer la contraseña",
        Description = "Genera el token de restablecimiento y lo envía en el cuerpo del correo del usuario.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetResetToken([FromBody] GetResetTokenCommand command)
    {
        await Mediator.Send(command);
        return NoContent();
    }

    [HttpPost("reset-password")]
    [SwaggerOperation(
        Summary = "Restablecer la contraseña",
        Description = "Cambia la contraseña con el token recibido por correo y deja al usuario activo.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordCommand command)
    {
        await Mediator.Send(command);
        return NoContent();
    }
}
