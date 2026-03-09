using Microsoft.EntityFrameworkCore;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Repositories;

namespace Mytril.Identity.Infrastructure.Persistence.Repositories;

public sealed class RoleRepository(IdentityDbContext dbContext) : IRoleRepository
{
    public async Task<IReadOnlyList<Role>> FindByAssignmentAsync(
        Guid userId,
        Guid tenantProductId,
        string accessContext,
        CancellationToken ct = default)
    {
        var normalizedContext = accessContext.ToLowerInvariant();

        var roleIds = await dbContext.UserRoleAssignments
            .Where(x => x.UserId == userId
                        && x.TenantProductId == tenantProductId
                        && x.AccessContext == normalizedContext)
            .Select(x => x.RoleId)
            .Distinct()
            .ToListAsync(ct);

        if (roleIds.Count == 0)
            return [];

        return await dbContext.Roles.Where(x => roleIds.Contains(x.Id)).ToListAsync(ct);
    }
}

