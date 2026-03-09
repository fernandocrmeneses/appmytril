using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Domain.Repositories;

public interface IPermissionRepository
{
    Task<IReadOnlyList<Permission>> FindByRolesAsync(
        IEnumerable<Guid> roleIds, CancellationToken ct = default);
}
