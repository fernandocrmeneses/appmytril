using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Application.Tests.Fixtures;

public static class UserTenantTestFactory
{
    public static UserTenant CreateActive(Guid? userId = null, Guid? tenantId = null) =>
        UserTenant.Create(userId ?? Guid.NewGuid(), tenantId ?? Guid.NewGuid());
}

