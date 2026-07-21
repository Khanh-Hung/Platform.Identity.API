using Application.Messaging;
using Identity.API.Application.Features.Users.Responses;

namespace Identity.API.Application.Features.Users.Queries.GetUserById;

public sealed class GetUserByIdQuery : IQuery<UserResponse>
{
    public Guid UserId { get; }

    public GetUserByIdQuery(Guid userId)
    {
        UserId = userId;
    }
}
