using Application.Messaging;
using Identity.API.Application.Features.UserMedias.Responses;

namespace Identity.API.Application.Features.UserMedias.Commands.SetImage;

public sealed class SetUserImageCommand : ICommand<UserMediaResponse>
{
    public string Type { get; }
    public SetUserImageRequest Request { get; }

    public SetUserImageCommand(string type, SetUserImageRequest request)
    {
        Type = type;
        Request = request;
    }
}
