using Platform.Application.Abstractions.Data;
using Platform.BuildingBlocks.DateTimes;
using Platform.Identity.API.Application.Abstractions.Messaging;
using Platform.Identity.API.Infrastructure.Persistence.Models;

namespace Platform.Identity.API.Infrastructure.Persistence.Inbox;

public sealed class InboxStore : IInboxStore
{
    private readonly IUnitOfWork _unitOfWork;

    public InboxStore(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> ExistsAsync(Guid messageId, string consumerGroup, CancellationToken cancellationToken = default)
    {
        var inboxRepository = _unitOfWork.GetRepository<InboxMessageModel>();
        var existingMessage = await inboxRepository.FindAsync(
            x => x.MessageId == messageId && x.ConsumerGroup == consumerGroup,
            false,
            cancellationToken);

        return existingMessage is not null;
    }

    public Task MarkProcessedAsync(
        Guid messageId,
        string consumerGroup,
        string messageType,
        CancellationToken cancellationToken = default)
    {
        return _unitOfWork.GetRepository<InboxMessageModel>().AddAsync(new InboxMessageModel
        {
            MessageId = messageId,
            ConsumerGroup = consumerGroup,
            MessageType = messageType,
            ProcessedAt = Clock.Now
        }, cancellationToken);
    }
}
