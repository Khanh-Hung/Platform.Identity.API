using Microsoft.AspNetCore.Http;
using Application.Abstractions.Data;
using Application.Messaging;
using BuildingBlocks.Responses;
using Identity.API.Application.Features.Users.Mappers;
using Identity.API.Application.Features.Users.Responses;
using Identity.API.Infrastructure.Persistence.Models;

namespace Identity.API.Application.Features.Users.Queries.LookupUser;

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
