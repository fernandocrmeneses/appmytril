using Microsoft.EntityFrameworkCore;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Repositories;

namespace Mytril.Identity.Infrastructure.Persistence.Repositories;

public sealed class UserTenantProductRepository(IdentityDbContext dbContext) : IUserTenantProductRepository
{
    public Task<UserTenantProduct?> FindActiveAsync(
        Guid userId,
        Guid tenantProductId,
        string accessContext,
        CancellationToken ct = default)
    {
        var context = accessContext.ToLowerInvariant();
        return dbContext.UserTenantProducts.FirstOrDefaultAsync(
            x => x.UserId == userId
                 && x.TenantProductId == tenantProductId
                 && x.AccessContext == context
                 && x.IsActive,
            ct);
    }
}

