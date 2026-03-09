using Mytril.Identity.Domain.Exceptions;
using Mytril.Identity.Domain.Repositories;
using Mytril.Identity.Domain.Services;

namespace Mytril.Identity.Infrastructure.Security;

public sealed class AuthorizationResolver(
    ITenantRepository tenantRepository,
    IRoleRepository roleRepository,
    IPermissionRepository permissionRepository) : IAuthorizationResolver
{
    public async Task<AuthorizationContext> ResolveAsync(
        Guid userId,
        Guid tenantId,
        Guid tenantProductId,
        string accessContext,
        CancellationToken ct = default)
    {
        var tenant = await tenantRepository.FindByIdAsync(tenantId, ct)
            ?? throw new NoTenantAccessException();

        var roles = await roleRepository.FindByAssignmentAsync(userId, tenantProductId, accessContext, ct);
        var roleIds = roles.Select(x => x.Id).ToArray();
        var permissions = await permissionRepository.FindByRolesAsync(roleIds, ct);

        return new AuthorizationContext(
            UserId: userId,
            TenantId: tenantId,
            TenantSlug: tenant.Slug,
            TenantProductId: tenantProductId,
            AccessContext: accessContext.ToLowerInvariant(),
            Audience: $"{tenant.Slug}:{accessContext.ToLowerInvariant()}",
            Roles: roles.Select(x => x.Name).Distinct().ToArray(),
            Permissions: permissions.Select(x => x.Name).Distinct().ToArray());
    }
}

