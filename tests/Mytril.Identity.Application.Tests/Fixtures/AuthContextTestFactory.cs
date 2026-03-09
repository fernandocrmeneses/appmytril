using Mytril.Identity.Domain.Services;

namespace Mytril.Identity.Application.Tests.Fixtures;

public static class AuthContextTestFactory
{
    public static AuthorizationContext Create(
        Guid? userId = null,
        Guid? tenantId = null,
        Guid? tenantProductId = null,
        string accessContext = "portal") =>
        new(
            userId ?? Guid.NewGuid(),
            tenantId ?? Guid.NewGuid(),
            "acme",
            tenantProductId ?? Guid.NewGuid(),
            accessContext,
            "acme:portal",
            ["admin"],
            ["users.read"]);
}

