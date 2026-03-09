using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Domain.Repositories;

public interface IUserTenantRepository
{
    Task<UserTenant?> FindActiveAsync(Guid userId, Guid tenantId, CancellationToken ct = default);
}
