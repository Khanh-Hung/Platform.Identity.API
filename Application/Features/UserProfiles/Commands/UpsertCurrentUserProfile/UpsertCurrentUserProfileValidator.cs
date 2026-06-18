using FluentValidation;
using Platform.BuildingBlocks.DateTimes;

namespace Platform.Identity.API.Application.Features.UserProfiles.Commands.UpsertCurrentUserProfile;

public sealed class UpsertCurrentUserProfileValidator : AbstractValidator<UpsertCurrentUserProfileCommand>
{
    public UpsertCurrentUserProfileValidator()
    {
        RuleFor(x => x.Request)
            .NotNull()
            .WithMessage("Request body is required.");

        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.DisplayName)
                .MaximumLength(100);

            RuleFor(x => x.Request.Bio)
                .MaximumLength(1000);

            RuleFor(x => x.Request.Location)
                .MaximumLength(200);

            RuleFor(x => x.Request.Gender)
                .MaximumLength(50);

            RuleFor(x => x.Request.PhoneNumber)
                .MaximumLength(30);

            RuleFor(x => x.Request.DateOfBirth)
                .LessThanOrEqualTo(DateOnly.FromDateTime(Clock.Now))
                .When(x => x.Request.DateOfBirth.HasValue)
                .WithMessage("Date of birth cannot be in the future.");
        });
    }
}
