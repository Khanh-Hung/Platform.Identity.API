using Microsoft.AspNetCore.Http;
using Platform.Application.Abstractions.Data;
using Platform.Application.Messaging;
using Platform.BuildingBlocks.Abstractions;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.UserMedias.Mappers;
using Platform.Identity.API.Application.Features.UserMedias.Responses;
using Platform.Identity.API.Domain.Enums;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.UserMedias.Queries.GetImage;

public sealed class GetUserImageHandler : IQueryHandler<GetUserImageQuery, UserMediaResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserProvider _currentUserProvider;

    public GetUserImageHandler(IUnitOfWork unitOfWork, ICurrentUserProvider currentUserProvider)
    {
        _unitOfWork = unitOfWork;
        _currentUserProvider = currentUserProvider;
    }

    public async Task<Result<UserMediaResponse>> Handle(GetUserImageQuery query, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(_currentUserProvider.CurrentUserId, out var currentUserId))
            return Result<UserMediaResponse>.Failure(StatusCodes.Status401Unauthorized, "Current user is invalid.");

        var userModel = await _unitOfWork
            .GetRepository<UserModel>()
            .FindAsync(
                x => x.IdentityId == currentUserId,
                true,
                cancellationToken,
                x => x.Medias);

        if (userModel is null)
            return Result<UserMediaResponse>.Failure(StatusCodes.Status404NotFound, "User profile not found.");

        Console.WriteLine($"[DEBUG] GetUserImageQuery type: {query.Type}");
        Console.WriteLine($"[DEBUG] userModel.Medias count: {userModel.Medias.Count}");
        foreach (var m in userModel.Medias)
        {
            Console.WriteLine($"[DEBUG] - Media Id: {m.Id}, Type: {m.Type} ({(int)m.Type}), Url: {m.Url}, IsSoftDeleted: {m.IsSoftDeleted}");
        }

        var mediaType = Enum.Parse<UserMediaType>(query.Type, true);
        var media = userModel.Medias.FirstOrDefault(x => x.Type == mediaType);

        if (media is null)
            return Result<UserMediaResponse>.Failure(StatusCodes.Status404NotFound, "User image not found.");

        return Result<UserMediaResponse>.Success(media.ToResponse());
    }
}
