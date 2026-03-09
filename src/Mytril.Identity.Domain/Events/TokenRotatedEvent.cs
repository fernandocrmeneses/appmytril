namespace Mytril.Identity.Domain.Events;

public record TokenRotatedEvent(
    Guid UserId,
    Guid TenantId,
    Guid TenantProductId,
    string AccessContext,
    Guid OldSessionId,
    Guid NewSessionId,
    string IpAddress,
    string TraceId
) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public string EventType => "TOKEN_ROTATED";
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
