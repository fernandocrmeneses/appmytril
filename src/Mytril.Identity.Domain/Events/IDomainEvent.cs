namespace Mytril.Identity.Domain.Events;

public interface IDomainEvent
{
    Guid EventId { get; }
    string EventType { get; }
    DateTime OccurredAt { get; }
    string TraceId { get; }
}
