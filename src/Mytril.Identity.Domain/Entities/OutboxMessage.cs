using Mytril.Identity.Domain.Enums;

namespace Mytril.Identity.Domain.Entities;

public class OutboxMessage
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string EventType { get; set; } = default!;
    public string EventVersion { get; set; } = default!;
    public string Source { get; set; } = default!;
    public string Payload { get; set; } = default!;
    public OutboxStatusEnum Status { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
