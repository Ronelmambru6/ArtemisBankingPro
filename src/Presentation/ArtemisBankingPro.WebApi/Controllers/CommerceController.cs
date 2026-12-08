using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Dtos.Commerces;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Features.Commerces.Commands;
using ArtemisBankingPro.Core.Application.Features.Commerces.Queries;
using ArtemisBankingPro.Core.Application.Features.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApi.Controllers;

[ApiController]
[Route("api/commerce")]
[Authorize(Roles = "Administrador")]
[Produces("application/json")]
public class CommerceController(IMediator mediator) : ControllerBase
{
    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")
        ?? User.FindFirstValue("uid")
        ?? User.FindFirstValue("id")
        ?? string.Empty;

    /// <summary>Listado paginado. status: activo (por defecto), inactivo o todos.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<CommerceListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? status = null) =>
        ToActionResult(await mediator.Send(new GetCommercesQuery(page, pageSize, status)), Ok);

    /// <summary>Detalle del comercio con su usuario asociado.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CommerceDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id) =>
        ToActionResult(await mediator.Send(new GetCommerceByIdQuery(id)), Ok);

    /// <summary>Crea un comercio activo (sin usuario).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreatedCommerceResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CommerceRequest body) =>
        ToActionResult(await mediator.Send(new CreateCommerceCommand(body, CurrentUserId)),
            data => CreatedAtAction(nameof(GetById), new { id = data.Id }, data));

    /// <summary>Actualiza los datos del comercio (no su estado).</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] CommerceRequest body) =>
        ToActionResult(await mediator.Send(new UpdateCommerceCommand(id, body, CurrentUserId)), _ => NoContent());

    /// <summary>Activa o desactiva el comercio. Al desactivar, su usuario queda inactivo.</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(int id, [FromBody] ChangeCommerceStatusRequest body) =>
        ToActionResult(await mediator.Send(new ChangeCommerceStatusCommand(id, body.Status, CurrentUserId)), _ => NoContent());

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

        if (result.ErrorDetails is not null)
            return StatusCode(status, result.ErrorDetails);

        var problem = new ProblemDetails { Status = status, Title = result.Error, Instance = HttpContext.Request.Path };
        problem.Extensions["errors"] = result.Errors;
        return StatusCode(status, problem);
    }
}
