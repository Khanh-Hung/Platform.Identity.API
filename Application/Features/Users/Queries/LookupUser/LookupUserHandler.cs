using Microsoft.AspNetCore.Http;
using Platform.Application.Abstractions.Data;
using Platform.Application.Messaging;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.Users.Mappers;
using Platform.Identity.API.Application.Features.Users.Responses;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.Users.Queries.LookupUser;

public sealed class LookupUserHandler : IQueryHandler<LookupUserQuery, UserResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public LookupUserHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserResponse>> Handle(LookupUserQuery query, CancellationToken cancellationToken)
    {
        var searchTerm = query.Query.Trim().ToLower();

        var userModel = await _unitOfWork
            .GetRepository<UserModel>()
            .FindAsync(
                x => x.Email.ToLower() == searchTerm || x.UserName.ToLower() == searchTerm,
                true,
                cancellationToken);

        if (userModel is null)
        {
            return Result<UserResponse>.Failure(StatusCodes.Status404NotFound, "User not found.");
        }

        return Result<UserResponse>.Success(userModel.ToResponse());
    }
}
