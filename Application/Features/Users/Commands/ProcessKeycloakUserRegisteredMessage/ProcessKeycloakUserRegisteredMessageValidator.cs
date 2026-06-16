using FluentValidation;

namespace Platform.Identity.API.Application.Features.Users.Commands.ProcessKeycloakUserRegisteredMessage;

public sealed class ProcessKeycloakUserRegisteredMessageValidator : AbstractValidator<ProcessKeycloakUserRegisteredMessageCommand>
{
    public ProcessKeycloakUserRegisteredMessageValidator()
    {
        RuleFor(x => x.MessageId)
            .NotEmpty();

        RuleFor(x => x.IdentityId)
            .NotEmpty();

        RuleFor(x => x.UserName)
            .NotEmpty();

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.ConsumerGroup)
            .NotEmpty();
    }
}
