using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.BuildingBlocks.Requests;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.Users.Commands.AssignRealmRole;
using Platform.Identity.API.Application.Features.Users.Commands.SyncUserSession;
using Platform.Identity.API.Application.Features.Users.Queries.GetCurrentUser;
using Platform.Identity.API.Application.Features.Users.Queries.GetUserById;
using Platform.Identity.API.Application.Features.Users.Queries.GetAll;
using Platform.Identity.API.Application.Features.Users.Queries.LookupUser;

namespace Platform.Identity.API.Presentation.Http;

[Authorize]
[Route("api/users")]
[ApiController]
public sealed class UsersController : ControllerBase
{
    private readonly ISender _sender;

    public UsersController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Gets all users with pagination and search.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> GetAll([FromQuery] PagingRequest pageRequest, [FromQuery] string? search, CancellationToken cancellationToken)
    {
        var query = new GetAllUsersQuery
        {
            Page = pageRequest.Page,
            PageSize = pageRequest.PageSize,
            SearchTerm = search
        };
        var result = await _sender.Send(query, cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Gets the current user profile.
    /// </summary>
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetCurrentUserQuery(), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Looks up a user by exact email or username.
    /// </summary>
    [HttpGet("lookup")]
    public async Task<IActionResult> Lookup([FromQuery] string query, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new LookupUserQuery(query), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Gets a user profile by id.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetUserByIdQuery(id), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Syncs the current user session.
    /// </summary>
    [HttpPost("sync")]
    public async Task<IActionResult> Sync(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new SyncUserSessionCommand(), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Assigns a realm role to a user.
    /// </summary>
    [HttpPost("roles")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> AssignRealmRole([FromBody] AssignRealmRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new AssignRealmRoleCommand(request), cancellationToken);
        return result.ToActionResult();
    }
}
