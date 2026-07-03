using Platform.Application.Messaging;
using Platform.Identity.API.Application.Features.Users.Responses;

namespace Platform.Identity.API.Application.Features.Users.Queries.LookupUser;

public sealed class LookupUserQuery : IQuery<UserResponse>
{
    public string Query { get; }

    public LookupUserQuery(string query)
    {
        Query = query;
    }
}
