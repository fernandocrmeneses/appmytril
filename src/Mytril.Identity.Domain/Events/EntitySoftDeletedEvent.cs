namespace Mytril.Identity.Domain.Events;

public record EntitySoftDeletedEvent(
    string EntityName,
    Guid EntityId,
    Guid DeletedBy
) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public string EventType => "ENTITY_SOFT_DELETED";
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
    public string TraceId { get; } = Guid.NewGuid().ToString();
}
