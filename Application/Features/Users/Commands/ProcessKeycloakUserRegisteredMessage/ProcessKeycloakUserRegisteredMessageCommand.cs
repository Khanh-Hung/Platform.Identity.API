using MediatR;
using Platform.Application.Messaging;

namespace Platform.Identity.API.Application.Features.Users.Commands.ProcessKeycloakUserRegisteredMessage;

public sealed class ProcessKeycloakUserRegisteredMessageCommand : ICommand, IHasPreCommitEvent
{
    public Guid MessageId { get; }
    public Guid IdentityId { get; }
    public string UserName { get; }
    public string Email { get; }
    public string? FirstName { get; }
    public string? LastName { get; }
    public DateTime OccurredAt { get; }
    public string ConsumerGroup { get; }
    public List<INotification> PreCommitEvents { get; } = [];

    public ProcessKeycloakUserRegisteredMessageCommand(
        Guid messageId,
        Guid identityId,
        string userName,
        string email,
        DateTime occurredAt,
        string consumerGroup,
        string? firstName = null,
        string? lastName = null)
    {
        MessageId = messageId;
        IdentityId = identityId;
        UserName = userName;
        Email = email;
        FirstName = firstName;
        LastName = lastName;
        OccurredAt = occurredAt;
        ConsumerGroup = consumerGroup;
    }
}
