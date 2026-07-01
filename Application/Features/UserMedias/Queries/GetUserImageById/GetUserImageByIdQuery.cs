using Platform.Application.Messaging;
using Platform.Identity.API.Application.Features.UserMedias.Responses;

namespace Platform.Identity.API.Application.Features.UserMedias.Queries.GetUserImageById
{
    public sealed class GetUserImageByIdQuery : IQuery<UserMediaResponse>
    {
        public Guid UserId { get; }
        public string Type { get; }

        public GetUserImageByIdQuery(Guid userId, string type)
        {
            UserId = userId;
            Type = type;
        }
    }
}
