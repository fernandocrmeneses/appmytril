using Microsoft.EntityFrameworkCore;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Repositories;

namespace Mytril.Identity.Infrastructure.Persistence.Repositories;

public sealed class TenantRepository(IdentityDbContext dbContext) : ITenantRepository
{
    public Task<Tenant?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Tenants.FirstOrDefaultAsync(x => x.Id == id && x.IsActive, ct);

    public Task<Tenant?> FindBySlugAsync(string slug, CancellationToken ct = default) =>
        dbContext.Tenants.FirstOrDefaultAsync(x => x.Slug == slug && x.IsActive, ct);
}

