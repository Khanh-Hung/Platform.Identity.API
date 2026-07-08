using Platform.Application.Abstractions.Data;
using Platform.Application.Messaging;
using Platform.BuildingBlocks.Responses;
using Platform.Identity.API.Application.Features.UserMedias.Mappers;
using Platform.Identity.API.Application.Features.UserMedias.Responses;
using Platform.Identity.API.Domain.Enums;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Application.Features.UserMedias.Queries.GetUserImageById
{
    public sealed class GetUserImageByIdHandler : IQueryHandler<GetUserImageByIdQuery, UserMediaResponse>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetUserImageByIdHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Result<UserMediaResponse>> Handle(GetUserImageByIdQuery query, CancellationToken cancellationToken)
        {
            if (!Enum.TryParse<UserMediaType>(query.Type, true, out var mediaType))
                return Result<UserMediaResponse>.Failure(StatusCodes.Status400BadRequest, "Invalid image type.");

            var userRepository = _unitOfWork.GetRepository<UserModel>();
            var user = await userRepository.FindAsync(
                x => x.Id == query.UserId || x.IdentityId == query.UserId,
                true,
                cancellationToken);

            if (user is null)
                return Result<UserMediaResponse>.Success(null!);

            var mediaRepository = _unitOfWork.GetRepository<UserMediaModel>();
            var media = await mediaRepository.FindAsync(
                x => x.UserId == user.Id && x.Type == mediaType,
                true,
                cancellationToken);

            if (media is null)
                return Result<UserMediaResponse>.Success(null!);

            return Result<UserMediaResponse>.Success(media.ToResponse());
        }
    }
}
