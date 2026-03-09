namespace Mytril.Identity.Domain.Entities;

public class UserTenant
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid TenantId { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private UserTenant() { }

    public static UserTenant Create(Guid userId, Guid tenantId) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TenantId = tenantId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
}
