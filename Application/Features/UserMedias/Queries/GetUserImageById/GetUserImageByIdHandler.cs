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

            var mediaRepository = _unitOfWork.GetRepository<UserMediaModel>();
            var media = await mediaRepository.FindAsync(
                x => (x.UserId == query.UserId || x.User.IdentityId == query.UserId) && x.Type == mediaType,
                true,
                cancellationToken,
                x => x.User);

            if (media is null)
                return Result<UserMediaResponse>.Success(null!);

            return Result<UserMediaResponse>.Success(media.ToResponse());
        }
    }
}
