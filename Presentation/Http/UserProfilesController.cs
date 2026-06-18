using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.UserProfiles.Commands.UpsertCurrentUserProfile;
using Platform.Identity.API.Application.Features.UserProfiles.Queries.GetCurrentUserProfile;

namespace Platform.Identity.API.Presentation.Http;

[Authorize]
[Route("api/users/me/profile")]
[ApiController]
public sealed class UserProfilesController : ControllerBase
{
    private readonly ISender _sender;

    public UserProfilesController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Gets the current user's profile details.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetCurrentUserProfileQuery(), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Creates or updates the current user's profile details.
    /// </summary>
    [HttpPut]
    public async Task<IActionResult> Upsert(
        [FromBody] UpsertCurrentUserProfileRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new UpsertCurrentUserProfileCommand(request), cancellationToken);
        return result.ToActionResult();
    }
}
