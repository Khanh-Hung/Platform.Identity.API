using System.Text.Json;
using Platform.Application.Abstractions.Data;
using Platform.Contracts.Messages.Identity;
using Platform.Identity.API.Application.Abstractions.Messaging;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Infrastructure.Outbox;

public sealed class OutboxWriter : IOutboxWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IUnitOfWork _unitOfWork;

    public OutboxWriter(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task EnqueueUserSyncedAsync(IdentityUserSynced message, CancellationToken cancellationToken = default)
    {
        return EnqueueAsync(IdentityMessageTypes.IdentityUserSynced, message, cancellationToken);
    }

    private async Task EnqueueAsync<TMessage>(string messageType, TMessage message, CancellationToken cancellationToken)
    {
        var outboxMessage = new OutboxMessageModel
        {
            MessageType = messageType,
            Payload = JsonSerializer.Serialize(message, JsonOptions)
        };

        await _unitOfWork.GetRepository<OutboxMessageModel>().AddAsync(outboxMessage, cancellationToken);
    }
}
