using Platform.Contracts.Messages.Identity;
using Platform.Messaging.Models;

namespace Platform.Identity.API.Infrastructure.Messaging;

public sealed class IdentityUserSyncedDeadLetterEnvelope : KafkaDeadLetterEnvelope<IdentityUserSynced>
{
}
