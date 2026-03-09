namespace Mytril.Identity.Domain.Events;

public record AuthLoginSuccessEvent(
    Guid UserId,
    Guid TenantId,
    Guid TenantProductId,
    string AccessContext,
    string IpAddress,
    string TraceId
) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public string EventType => "AUTH_LOGIN_SUCCESS";
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
