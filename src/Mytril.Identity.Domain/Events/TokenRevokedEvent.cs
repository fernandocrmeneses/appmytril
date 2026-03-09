namespace Mytril.Identity.Domain.Events;

public record TokenRevokedEvent(
    Guid UserId,
    Guid SessionId,
    string Reason,
    string TraceId
) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public string EventType => "TOKEN_REVOKED";
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
