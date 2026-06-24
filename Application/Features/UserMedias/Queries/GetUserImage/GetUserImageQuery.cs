using Platform.Application.Messaging;
using Platform.Identity.API.Application.Features.UserMedias.Responses;

namespace Platform.Identity.API.Application.Features.UserMedias.Queries.GetUserImage;

public sealed class GetUserImageQuery : IQuery<UserMediaResponse>
{
    public string Type { get; }

    public GetUserImageQuery(string type)
    {
        Type = type;
    }
}
