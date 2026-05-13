using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Application.Messaging;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.Users.Responses;

namespace Platform.Identity.API.Application.Features.Users.Queries.GetUserById;

public sealed class GetUserByIdHandler : IQueryHandler<GetUserByIdQuery, UserResponse>
{
    private readonly IUserReadService _userReadService;

    public GetUserByIdHandler(IUserReadService userReadService)
    {
        _userReadService = userReadService;
    }

    public async Task<Result<UserResponse>> Handle(GetUserByIdQuery query, CancellationToken cancellationToken)
    {
        var user = await _userReadService.GetUserByIdAsync(query.UserId, cancellationToken);

        if (user is null)
            return Result<UserResponse>.Failure(StatusCodes.Status404NotFound, "User not found.");

        return Result<UserResponse>.Success(user);
    }
}
