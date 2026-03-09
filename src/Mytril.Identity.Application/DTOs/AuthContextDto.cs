using Mytril.Identity.Domain.Services;

namespace Mytril.Identity.Application.DTOs;

public record AuthContextDto(
    Guid TenantId,
    string TenantSlug,
    Guid TenantProductId,
    string AccessContext,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions
)
{
    public static AuthContextDto From(AuthorizationContext ctx) =>
        new(ctx.TenantId, ctx.TenantSlug, ctx.TenantProductId, ctx.AccessContext, ctx.Roles, ctx.Permissions);
}
