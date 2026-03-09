using Microsoft.EntityFrameworkCore;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Repositories;

namespace Mytril.Identity.Infrastructure.Persistence.Repositories;

public sealed class UserTenantRepository(IdentityDbContext dbContext) : IUserTenantRepository
{
    public Task<UserTenant?> FindActiveAsync(Guid userId, Guid tenantId, CancellationToken ct = default) =>
        dbContext.UserTenants.FirstOrDefaultAsync(x => x.UserId == userId && x.TenantId == tenantId && x.IsActive, ct);
}

