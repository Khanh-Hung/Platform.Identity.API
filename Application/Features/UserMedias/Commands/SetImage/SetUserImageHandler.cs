using Platform.Application.Abstractions.Data;
using Platform.Application.Messaging;
using Platform.BuildingBlocks.Abstractions;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.UserMedias.Mappers;
using Platform.Identity.API.Application.Features.UserMedias.Responses;
using Platform.Identity.API.Domain;
using Platform.Identity.API.Domain.Enums;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.UserMedias.Commands.SetImage;

public sealed class SetUserImageHandler : ICommandHandler<SetUserImageCommand, UserMediaResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserProvider _currentUserProvider;

    public SetUserImageHandler(IUnitOfWork unitOfWork, ICurrentUserProvider currentUserProvider)
    {
        _unitOfWork = unitOfWork;
        _currentUserProvider = currentUserProvider;
    }

    public async Task<Result<UserMediaResponse>> Handle(SetUserImageCommand command, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(_currentUserProvider.CurrentUserId, out var currentUserId))
            return Result<UserMediaResponse>.Failure(StatusCodes.Status401Unauthorized, "Current user is invalid.");

        var userRepository = _unitOfWork.GetRepository<UserModel>();
        var userModel = await userRepository.FindAsync(
            x => x.IdentityId == currentUserId,
            false,
            cancellationToken,
            x => x.Medias);

        if (userModel is null)
            return Result<UserMediaResponse>.Failure(StatusCodes.Status404NotFound, "User profile not found.");

        var mediaRepository = _unitOfWork.GetRepository<UserMediaModel>();
        var mediaType = Enum.Parse<UserMediaType>(command.Type, true);
        var existingMedia = userModel.Medias.FirstOrDefault(x => x.Type == mediaType);

        var media = new UserMedia(
            userModel.Id,
            mediaType,
            command.Request.BlobName,
            command.Request.ContainerName,
            command.Request.FileName,
            command.Request.ContentType,
            command.Request.Size,
            command.Request.AltText,
            command.Request.Url);

        Console.WriteLine($"[DEBUG] SetUserImageCommand type: {command.Type}");
        Console.WriteLine($"[DEBUG] command.Request.Url: {command.Request.Url}");
        Console.WriteLine($"[DEBUG] existingMedia is null: {existingMedia is null}");

        if (existingMedia is null)
        {
            await mediaRepository.AddAsync(media.ToPersistence(), cancellationToken);
            Console.WriteLine("[DEBUG] Added new media persistence to repository.");
        }
        else
        {
            existingMedia.ApplyDomainState(media);
            mediaRepository.Update(existingMedia);
            media = existingMedia.ToDomain();
            Console.WriteLine("[DEBUG] Updated existing media persistence.");
        }

        var affectedRows = await _unitOfWork.SaveChangesAsync(cancellationToken);
        Console.WriteLine($"[DEBUG] SaveChangesAsync affected rows: {affectedRows}");
        return Result<UserMediaResponse>.Success(media.ToResponse());
    }
}
