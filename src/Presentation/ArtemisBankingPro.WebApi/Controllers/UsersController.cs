using System.Security.Claims;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Features.Users.Commands;
using ArtemisBankingPro.Core.Application.Features.Users.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBankingPro.WebApi.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Administrador")]
[Produces("application/json")]
public class UsersController(IMediator mediator) : ControllerBase
{
    /// <summary>Id del administrador autenticado (según cómo el #10 nombre el claim).</summary>
    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")
        ?? User.FindFirstValue("uid")
        ?? User.FindFirstValue("id")
        ?? string.Empty;

    /// <summary>Listado paginado de usuarios (sin Comercio).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetUsers([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? role = null) =>
        ToActionResult(await mediator.Send(new GetUsersQuery(page, pageSize, role)), Ok);

    /// <summary>Listado paginado de usuarios con rol Comercio.</summary>
    [HttpGet("commerce")]
    [ProducesResponseType(typeof(PagedResultDto<CommerceUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCommerceUsers([FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        ToActionResult(await mediator.Send(new GetCommerceUsersQuery(page, pageSize)), Ok);

    /// <summary>Detalle de un usuario con su cuenta principal.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(UserDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id) =>
        ToActionResult(await mediator.Send(new GetUserByIdQuery(id)), Ok);

    /// <summary>Crea un usuario Administrador, Cajero o Cliente (inactivo).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreatedUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest body) =>
        ToActionResult(await mediator.Send(new CreateUserCommand(body, CurrentUserId)),
            data => CreatedAtAction(nameof(GetById), new { id = data.Id }, data));

    /// <summary>Crea el usuario Comercio de un comercio (inactivo).</summary>
    [HttpPost("commerce/{commerceId:int}")]
    [ProducesResponseType(typeof(CreatedCommerceUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCommerceUser(int commerceId, [FromBody] CreateCommerceUserRequest body) =>
        ToActionResult(await mediator.Send(new CreateCommerceUserCommand(commerceId, body, CurrentUserId)),
            data => CreatedAtAction(nameof(GetById), new { id = data.Id }, data));

    /// <summary>Actualiza los datos de un usuario (no su rol).</summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateUserRequest body) =>
        ToActionResult(await mediator.Send(new UpdateUserCommand(id, body, CurrentUserId)), _ => NoContent());

    /// <summary>Activa o inactiva un usuario.</summary>
    [HttpPatch("{id}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(string id, [FromBody] ChangeUserStatusRequest body) =>
        ToActionResult(await mediator.Send(new ChangeUserStatusCommand(id, body.Status, CurrentUserId)), _ => NoContent());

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

        var problem = new ProblemDetails
        {
            Status = status,
            Title = result.Error,
            Instance = HttpContext.Request.Path
        };
        problem.Extensions["errors"] = result.Errors;
        return StatusCode(status, problem);
    }
}
