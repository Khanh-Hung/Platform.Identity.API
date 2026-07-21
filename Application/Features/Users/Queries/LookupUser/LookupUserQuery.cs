using Application.Messaging;
using Identity.API.Application.Features.Users.Responses;

namespace Identity.API.Application.Features.Users.Queries.LookupUser;

public sealed class LookupUserQuery : IQuery<UserResponse>
{
    public string Query { get; }

    public LookupUserQuery(string query)
    {
        Query = query;
    }
}
