using Microsoft.EntityFrameworkCore;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Repositories;

namespace Mytril.Identity.Infrastructure.Persistence.Repositories;

public sealed class PermissionRepository(IdentityDbContext dbContext) : IPermissionRepository
{
    public async Task<IReadOnlyList<Permission>> FindByRolesAsync(
        IEnumerable<Guid> roleIds,
        CancellationToken ct = default)
    {
        var ids = roleIds.Distinct().ToArray();
        if (ids.Length == 0)
            return [];

        var permissionIds = await dbContext.RolePermissions
            .Where(x => ids.Contains(x.RoleId))
            .Select(x => x.PermissionId)
            .Distinct()
            .ToListAsync(ct);

        if (permissionIds.Count == 0)
            return [];

        return await dbContext.Permissions.Where(x => permissionIds.Contains(x.Id)).ToListAsync(ct);
    }
}

