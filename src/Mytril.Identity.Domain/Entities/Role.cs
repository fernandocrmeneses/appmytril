namespace Mytril.Identity.Domain.Entities;

public class Role
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public Guid TenantId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Role() { }

    public static Role Create(string name, Guid tenantId, string? description = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            TenantId = tenantId,
            Description = description,
            CreatedAt = DateTime.UtcNow
        };
}
