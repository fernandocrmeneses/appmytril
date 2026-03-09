using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Application.Tests.Fixtures;

public static class UserTenantProductTestFactory
{
    public static UserTenantProduct CreateActive(Guid? userId = null, Guid? tenantProductId = null, string accessContext = "portal") =>
        UserTenantProduct.Create(userId ?? Guid.NewGuid(), tenantProductId ?? Guid.NewGuid(), accessContext);
}

