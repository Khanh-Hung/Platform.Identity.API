using Application.Messaging;
using BuildingBlocks.Requests;
using BuildingBlocks.Responses;
using Identity.API.Application.Features.Users.Responses;

namespace Identity.API.Application.Features.Users.Queries.GetAll;

public sealed class GetAllUsersQuery : PagingRequest, IQuery<PagedResult<UserResponse>>
{
    public string? SearchTerm { get; init; }
}
