using FluentValidation;

namespace Platform.Identity.API.Application.Features.Users.Queries.LookupUser;

public sealed class LookupUserValidator : AbstractValidator<LookupUserQuery>
{
    public LookupUserValidator()
    {
        RuleFor(x => x.Query)
            .NotEmpty()
            .WithMessage("Search query cannot be empty.")
            .MaximumLength(255)
            .WithMessage("Search query cannot exceed 255 characters.");
    }
}
