namespace Mytril.Identity.Domain.Repositories;

public interface IClaimRepository
{
    Task<IReadOnlyList<string>> FindClaimsByUserAsync(Guid userId, Guid tenantProductId, string accessContext, CancellationToken ct = default);
}
