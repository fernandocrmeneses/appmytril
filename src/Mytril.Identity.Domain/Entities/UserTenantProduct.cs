namespace Mytril.Identity.Domain.Entities;

public class UserTenantProduct
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid TenantProductId { get; private set; }
    public string AccessContext { get; private set; } = default!;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private UserTenantProduct() { }

    public static UserTenantProduct Create(Guid userId, Guid tenantProductId, string accessContext) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TenantProductId = tenantProductId,
            AccessContext = accessContext,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
}
