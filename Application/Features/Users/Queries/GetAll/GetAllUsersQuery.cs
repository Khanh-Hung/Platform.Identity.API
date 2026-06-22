using Platform.Application.Messaging;
using Platform.BuildingBlocks.Requests;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.Users.Responses;

namespace Platform.Identity.API.Application.Features.Users.Queries.GetAll;

public sealed class GetAllUsersQuery : PagingRequest, IQuery<PagedResult<UserResponse>>
{
    public string? SearchTerm { get; init; }
}
