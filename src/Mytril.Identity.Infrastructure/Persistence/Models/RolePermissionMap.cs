namespace Mytril.Identity.Infrastructure.Persistence.Models;

public sealed class RolePermissionMap
{
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }
}
