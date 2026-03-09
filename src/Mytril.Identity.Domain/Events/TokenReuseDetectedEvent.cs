namespace Mytril.Identity.Domain.Events;

public record TokenReuseDetectedEvent(
    Guid UserId,
    Guid SessionId,
    string IpAddress,
    string TraceId
) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public string EventType => "TOKEN_REUSE_DETECTED";
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
