using Application.Messaging;
using Identity.API.Application.Features.UserMedias.Responses;

namespace Identity.API.Application.Features.UserMedias.Queries.GetUserImage;

public sealed class GetUserImageQuery : IQuery<UserMediaResponse>
{
    public string Type { get; }

    public GetUserImageQuery(string type)
    {
        Type = type;
    }
}
