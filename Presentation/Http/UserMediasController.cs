using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.UserMedias.Commands.SetImage;
using Platform.Identity.API.Application.Features.UserMedias.Queries.GetUserImage;

namespace Platform.Identity.API.Presentation.Http;

[Authorize]
[Route("api/users/me/images")]
[ApiController]
public sealed class UserMediasController : ControllerBase
{
    private readonly ISender _sender;

    public UserMediasController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Gets a user image by type.
    /// </summary>
    [HttpGet("{type}")]
    public async Task<IActionResult> Get(string type, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetUserImageQuery(type), cancellationToken);
        return result.ToActionResult();
    }

    /// <summary>
    /// Sets a user image by type.
    /// </summary>
    [HttpPut("{type}")]
    public async Task<IActionResult> Set(
        string type,
        [FromBody] SetUserImageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new SetUserImageCommand(type, request), cancellationToken);
        return result.ToActionResult();
    }
}
