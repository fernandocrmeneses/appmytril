using Mytril.Identity.Domain.Events;

namespace Mytril.Identity.Domain.Ports;

public interface IEventPublisher
{
    Task PublishAsync(IDomainEvent @event, CancellationToken ct = default);
}
