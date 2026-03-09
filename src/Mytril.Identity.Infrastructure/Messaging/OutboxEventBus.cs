using System.Text.Json;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Enums;
using Mytril.Identity.Domain.Events;
using Mytril.Identity.Domain.Ports;
using Mytril.Identity.Infrastructure.Persistence;

namespace Mytril.Identity.Infrastructure.Messaging;

public sealed class OutboxEventBus(IdentityDbContext dbContext) : IEventPublisher
{
    public Task PublishAsync(IDomainEvent @event, CancellationToken ct = default)
    {
        var outbox = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventId = @event.EventId,
            EventType = @event.EventType,
            EventVersion = "1.0",
            Source = "mytril.identity",
            Payload = JsonSerializer.Serialize(@event, @event.GetType()),
            Status = OutboxStatusEnum.Pending,
            RetryCount = 0,
            MaxRetries = 5,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.OutboxMessages.Add(outbox);
        return Task.CompletedTask;
    }
}

