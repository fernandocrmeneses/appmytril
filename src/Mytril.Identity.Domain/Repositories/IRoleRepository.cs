using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Domain.Repositories;

public interface IRoleRepository
{
    Task<IReadOnlyList<Role>> FindByAssignmentAsync(
        Guid userId, Guid tenantProductId, string accessContext,
        CancellationToken ct = default);
}
