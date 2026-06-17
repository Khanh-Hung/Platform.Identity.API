using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.UserMedias.Commands.SetImage;
using Platform.Identity.API.Application.Features.UserMedias.Queries.GetImage;
using Platform.Identity.API.Application.Features.Users.Commands.AssignRealmRole;
using Platform.Identity.API.Application.Features.Users.Commands.SyncUserSession;
using Platform.Identity.API.Application.Features.Users.Queries.GetCurrentUser;
using Platform.Identity.API.Application.Features.Users.Queries.GetUserById;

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
    /// Gets the current user profile.
    /// </summary>
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetCurrentUserQuery(), cancellationToken);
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

    /// <summary>
    /// Gets a user image by type.
    /// </summary>
    [HttpGet("me/images/{type}")]
    public async Task<IActionResult> GetImage(string type, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetUserImageQuery(type), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Sets a user image by type.
    /// </summary>
    [HttpPut("me/images/{type}")]
    public async Task<IActionResult> SetImage(
        string type,
        [FromBody] SetUserImageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new SetUserImageCommand(type, request), cancellationToken);
        return result.ToActionResult();
    }
}
