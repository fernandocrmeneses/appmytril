namespace Mytril.Identity.Domain.Entities;

public class UserRoleAssignment
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public Guid TenantProductId { get; private set; }
    public string AccessContext { get; private set; } = default!;
    public DateTime CreatedAt { get; private set; }

    private UserRoleAssignment() { }

    public static UserRoleAssignment Create(Guid userId, Guid roleId, Guid tenantProductId, string accessContext) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            RoleId = roleId,
            TenantProductId = tenantProductId,
            AccessContext = accessContext,
            CreatedAt = DateTime.UtcNow
        };
}
