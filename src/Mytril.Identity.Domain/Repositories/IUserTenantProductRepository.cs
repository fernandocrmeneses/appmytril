using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Domain.Repositories;

public interface IUserTenantProductRepository
{
    Task<UserTenantProduct?> FindActiveAsync(
        Guid userId, Guid tenantProductId, string accessContext,
        CancellationToken ct = default);
}
