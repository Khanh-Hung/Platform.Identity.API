using FluentValidation;

namespace Platform.Identity.API.Application.Features.Users.Commands.AssignRealmRole;

public sealed class AssignRealmRoleValidator : AbstractValidator<AssignRealmRoleCommand>
{
    public AssignRealmRoleValidator()
    {
        RuleFor(x => x.Request.UserId)
            .NotEmpty();

        RuleFor(x => x.Request.RoleName)
            .NotEmpty()
            .MaximumLength(100);
    }
}
