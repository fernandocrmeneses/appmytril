namespace Mytril.Identity.Domain.Services;

public interface IAuthorizationResolver
{
    Task<AuthorizationContext> ResolveAsync(
        Guid userId, Guid tenantId, Guid tenantProductId,
        string accessContext, CancellationToken ct = default);
}
