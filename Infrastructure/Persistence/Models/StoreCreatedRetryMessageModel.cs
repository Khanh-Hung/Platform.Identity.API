using Platform.Domain.Common;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Identity.API.Infrastructure.Persistence.Models;

[Table("StoreCreatedRetryMessages")]
public sealed class StoreCreatedRetryMessageModel : Entity
{
    public Guid MessageId { get; set; }
    public Guid UserId { get; set; }
    public Guid StoreId { get; set; }
    public string ConsumerGroup { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public int RetryCount { get; set; }
    public DateTime NextAttemptAt { get; set; }
}
