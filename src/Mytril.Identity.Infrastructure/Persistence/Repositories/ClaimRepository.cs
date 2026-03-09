using Microsoft.EntityFrameworkCore;
using Mytril.Identity.Domain.Repositories;

namespace Mytril.Identity.Infrastructure.Persistence.Repositories;

public sealed class ClaimRepository(IdentityDbContext dbContext) : IClaimRepository
{
    public async Task<IReadOnlyList<string>> FindClaimsByUserAsync(
        Guid userId,
        Guid tenantProductId,
        string accessContext,
        CancellationToken ct = default)
    {
        var normalizedContext = accessContext.ToLowerInvariant();

        var roleClaims = await (
            from ura in dbContext.UserRoleAssignments
            join role in dbContext.Roles on ura.RoleId equals role.Id
            where ura.UserId == userId
                  && ura.TenantProductId == tenantProductId
                  && ura.AccessContext == normalizedContext
            select $"role:{role.Name}"
        ).Distinct().ToListAsync(ct);

        var permissionClaims = await (
            from ura in dbContext.UserRoleAssignments
            join rp in dbContext.RolePermissions on ura.RoleId equals rp.RoleId
            join permission in dbContext.Permissions on rp.PermissionId equals permission.Id
            where ura.UserId == userId
                  && ura.TenantProductId == tenantProductId
                  && ura.AccessContext == normalizedContext
            select permission.Name
        ).Distinct().ToListAsync(ct);

        return [.. roleClaims, .. permissionClaims];
    }
}

