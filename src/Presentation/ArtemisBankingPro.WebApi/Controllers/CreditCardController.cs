using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Dtos.Api;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Features.CreditCards.Commands;
using ArtemisBankingPro.Core.Application.Features.CreditCards.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ArtemisBankingPro.WebApi.Controllers;

/// <summary>Gestión de tarjetas de crédito. Requiere JWT con rol Administrador.</summary>
[Route("api/credit-card")]
[Authorize(Roles = "Administrador")]
[SwaggerTag("Gestión de tarjetas de crédito (solo Administrador)")]
public class CreditCardController : BaseApiController
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;

    [HttpGet]
    [SwaggerOperation(
        Summary = "Obtener tarjetas de crédito",
        Description = "Listado paginado (máximo 20 por página) de la más reciente a la más antigua. Por defecto solo activas. " +
                      "Filtros: status (activa, cancelada, todas) e identification (cédula del cliente).")]
    [ProducesResponseType(typeof(PagedResultDto<CreditCardApiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null, [FromQuery] string? identification = null) =>
        Ok(await Mediator.Send(new GetCreditCardsQuery(page, pageSize, status, identification)));

    [HttpPost]
    [SwaggerOperation(
        Summary = "Asignar tarjeta de crédito",
        Description = "Asigna una tarjeta activa, con deuda RD$0.00, a un cliente activo. Genera número de 16 dígitos, " +
                      "vencimiento a 3 años y CVC (guardado solo como hash SHA-256) y notifica al cliente por correo.")]
    [ProducesResponseType(typeof(CreditCardApiDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assign([FromBody] AssignCreditCardCommand command)
    {
        var card = await Mediator.Send(command with { AdminId = CurrentUserId });
        return CreatedAtAction(nameof(GetById), new { id = card.Id }, card);
    }

    [HttpGet("{id:int}")]
    [SwaggerOperation(
        Summary = "Ver detalles de una tarjeta",
        Description = "Información de la tarjeta y sus consumos, del más reciente al más antiguo. Los avances muestran AVANCE como comercio.")]
    [ProducesResponseType(typeof(CreditCardDetailApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id) => Ok(await Mediator.Send(new GetCreditCardByIdQuery(id)));

    [HttpPatch("{id:int}/limit")]
    [SwaggerOperation(
        Summary = "Editar límite de una tarjeta",
        Description = "Modifica el límite de una tarjeta activa. No puede ser menor que la deuda actual. Notifica al cliente por correo.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateLimit(int id, [FromBody] UpdateCreditCardLimitCommand command)
    {
        await Mediator.Send(command with { Id = id });
        return NoContent();
    }

    [HttpPatch("{id:int}/cancel")]
    [SwaggerOperation(
        Summary = "Cancelar tarjeta de crédito",
        Description = "Cancela una tarjeta activa sin deuda pendiente. No se elimina: se conserva su historial.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(int id)
    {
        await Mediator.Send(new CancelCreditCardCommand(id));
        return NoContent();
    }
}
