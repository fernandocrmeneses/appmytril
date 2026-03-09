namespace Mytril.Identity.Domain.Events;

public record SessionFamilyRevokedEvent(
    Guid UserId,
    string Reason,
    string TraceId
) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public string EventType => "SESSION_FAMILY_REVOKED";
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
