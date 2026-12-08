using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Dtos.HermesPay;
using ArtemisBankingPro.Core.Application.Features.HermesPay.Commands;
using ArtemisBankingPro.Core.Application.Features.HermesPay.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ArtemisBankingPro.WebApi.Controllers;

/// <summary>Hermes Pay: procesador de pagos con tarjeta de crédito a favor de comercios. Requiere JWT con rol Administrador o Comercio.</summary>
[Route("pay")]
[Authorize(Roles = "Administrador,Comercio")]
[SwaggerTag("Procesador de pagos Hermes Pay (Administrador y Comercio)")]
public class HermesPayController : BaseApiController
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
    private bool IsAdministrator => User.IsInRole("Administrador");

    [HttpGet("get-transactions/{commerceId:int}")]
    [SwaggerOperation(
        Summary = "Obtener transacciones de un comercio",
        Description = "Pagos recibidos en la cuenta principal del comercio, de la más reciente a la más antigua (máximo 20 por página). " +
                      "Administrador: usa el commerceId de la URL. Comercio: ignora la URL y usa el comercio asociado a su token.")]
    [ProducesResponseType(typeof(HermesTransactionsPageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransactions(int commerceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await Mediator.Send(new GetCommerceTransactionsQuery(commerceId, page, pageSize)
        {
            UserId = CurrentUserId,
            IsAdministrator = IsAdministrator
        }));

    [HttpPost("process-payment/{commerceId:int}")]
    [SwaggerOperation(
        Summary = "Procesar pago de un comercio",
        Description = "Cobra con tarjeta de crédito: aumenta la deuda de la tarjeta, acredita la cuenta principal del comercio y registra el consumo. " +
                      "Si el monto supera el crédito disponible se registra un consumo RECHAZADO y responde 400. Administrador: usa el commerceId de la URL. " +
                      "Comercio: ignora la URL y usa el comercio asociado a su token.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ProcessPayment(int commerceId, [FromBody] ProcessPaymentCommand command)
    {
        await Mediator.Send(command with
        {
            CommerceId = commerceId,
            UserId = CurrentUserId,
            IsAdministrator = IsAdministrator
        });
        return NoContent();
    }
}
