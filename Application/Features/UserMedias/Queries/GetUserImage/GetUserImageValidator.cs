using FluentValidation;
using Identity.API.Domain.Enums;

namespace Identity.API.Application.Features.UserMedias.Queries.GetUserImage;

public sealed class GetUserImageValidator : AbstractValidator<GetUserImageQuery>
{
    public GetUserImageValidator()
    {
        RuleFor(x => x.Type)
            .Must(type => Enum.TryParse<UserMediaType>(type, true, out _))
            .WithMessage("User image type must be avatar.");
    }
}
