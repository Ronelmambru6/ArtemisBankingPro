using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Dtos.Api;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Features.SavingsAccounts.Commands;
using ArtemisBankingPro.Core.Application.Features.SavingsAccounts.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ArtemisBankingPro.WebApi.Controllers;

/// <summary>Gestión de cuentas de ahorro. Requiere JWT con rol Administrador.</summary>
[Route("api/savings-account")]
[Authorize(Roles = "Administrador")]
[SwaggerTag("Gestión de cuentas de ahorro (solo Administrador)")]
public class SavingsAccountController : BaseApiController
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;

    [HttpGet]
    [SwaggerOperation(
        Summary = "Obtener listado de cuentas de ahorro",
        Description = "Listado paginado (máximo 20 por página) de la más reciente a la más antigua. Por defecto solo activas. " +
                      "Filtros: identification (cédula), status (activa, cancelada, todas) y type (principal, secundaria, todas).")]
    [ProducesResponseType(typeof(PagedResultDto<SavingsAccountApiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? identification = null,
        [FromQuery] string? status = null, [FromQuery] string? type = null) =>
        Ok(await Mediator.Send(new GetSavingsAccountsQuery(page, pageSize, identification, status, type)));

    [HttpPost]
    [SwaggerOperation(
        Summary = "Asignar cuenta de ahorro secundaria a cliente",
        Description = "Crea una cuenta secundaria activa con número único de 9 dígitos. Un balance inicial mayor que cero " +
                      "se registra como transacción de CRÉDITO. No crea cuentas principales.")]
    [ProducesResponseType(typeof(SavingsAccountApiDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assign([FromBody] AssignSavingsAccountCommand command)
    {
        var account = await Mediator.Send(command with { AdminId = CurrentUserId });
        return CreatedAtAction(nameof(GetTransactions), new { accountNumber = account.AccountNumber }, account);
    }

    [HttpGet("{accountNumber}/transactions")]
    [SwaggerOperation(
        Summary = "Obtener detalles de transacciones por cuenta",
        Description = "Historial paginado (máximo 20 por página) de la cuenta, de la transacción más reciente a la más antigua.")]
    [ProducesResponseType(typeof(SavingsAccountTransactionsApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransactions(
        string accountNumber, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await Mediator.Send(new GetAccountTransactionsQuery(accountNumber, page, pageSize)));

    [HttpPatch("{accountNumber}/cancel")]
    [SwaggerOperation(
        Summary = "Cancelar cuenta de ahorro secundaria",
        Description = "Cancela una cuenta secundaria activa. Si tiene balance, se transfiere a la cuenta principal del cliente " +
                      "(DÉBITO y CRÉDITO). Las cuentas principales no pueden cancelarse.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(string accountNumber)
    {
        await Mediator.Send(new CancelSavingsAccountCommand(accountNumber) { AdminId = CurrentUserId });
        return NoContent();
    }
}
