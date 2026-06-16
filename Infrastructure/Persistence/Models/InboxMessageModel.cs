using Platform.Domain.Common;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Identity.API.Infrastructure.Persistence.Models;

[Table("InboxMessages")]
public sealed class InboxMessageModel : Entity
{
    public Guid MessageId { get; set; }
    public string ConsumerGroup { get; set; } = string.Empty;
    public string MessageType { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
}
