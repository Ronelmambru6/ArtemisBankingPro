using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Loans;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Features.Loans.Commands;
using ArtemisBankingPro.Core.Application.Features.Loans.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApi.Controllers;

[ApiController]
[Route("api/loan")]
[Authorize(Roles = "Administrador")]
[Produces("application/json")]
public class LoanController(IMediator mediator) : ControllerBase
{
    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")
        ?? User.FindFirstValue("uid")
        ?? User.FindFirstValue("id")
        ?? string.Empty;

    /// <summary>Listado paginado. status: activos (por defecto), completados o todos.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<LoanListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetLoans([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null, [FromQuery] string? identification = null) =>
        ToActionResult(await mediator.Send(new GetLoansQuery(page, pageSize, status, identification)), Ok);

    /// <summary>Detalle con tabla de amortización.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(LoanDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id) =>
        ToActionResult(await mediator.Send(new GetLoanByIdQuery(id)), Ok);

    /// <summary>Asigna un préstamo. Si el cliente es de alto riesgo responde 409 hasta que se envíe confirmHighRisk: true.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreatedLoanResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(HighRiskResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateLoanRequest body) =>
        ToActionResult(await mediator.Send(new CreateLoanCommand(body, CurrentUserId)),
            data => CreatedAtAction(nameof(GetById), new { id = data.Id }, data));

    /// <summary>Cambia la tasa y recalcula las cuotas futuras pendientes.</summary>
    [HttpPatch("{id}/rate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateRate(string id, [FromBody] UpdateLoanRateRequest body) =>
        ToActionResult(await mediator.Send(new UpdateLoanRateCommand(id, body.AnnualInterestRate, CurrentUserId)), _ => NoContent());

    private IActionResult ToActionResult<T>(FeatureResult<T> result, Func<T, IActionResult> onSuccess)
    {
        if (result.Success)
            return onSuccess(result.Data!);

        var status = result.ErrorType switch
        {
            FeatureErrorType.NotFound => StatusCodes.Status404NotFound,
            FeatureErrorType.Conflict => StatusCodes.Status409Conflict,
            FeatureErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest
        };

        // Respuestas con cuerpo propio (p. ej. el 409 de alto riesgo con los montos de deuda).
        if (result.ErrorDetails is not null)
            return StatusCode(status, result.ErrorDetails);

        var problem = new ProblemDetails { Status = status, Title = result.Error, Instance = HttpContext.Request.Path };
        problem.Extensions["errors"] = result.Errors;
        return StatusCode(status, problem);
    }
}
