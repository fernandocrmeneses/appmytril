namespace Mytril.Identity.Domain.Services;

public record AuthorizationContext(
    Guid UserId,
    Guid TenantId,
    string TenantSlug,
    Guid TenantProductId,
    string AccessContext,
    string Audience,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions
);
