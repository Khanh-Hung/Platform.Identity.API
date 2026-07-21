using Contracts.Messages.Identity;
using Messaging.Models;

namespace Identity.API.Infrastructure.Messaging;

public sealed class IdentityUserSyncedDeadLetterEnvelope : KafkaDeadLetterEnvelope<IdentityUserSynced>
{
}
