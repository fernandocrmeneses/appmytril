using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Services;
using Mytril.Identity.Domain.ValueObjects;

namespace Mytril.Identity.Infrastructure.Services;

public sealed class SessionService : ISessionService
{
    public Task<Session> CreateSessionAsync(
        Guid userId,
        AuthorizationContext context,
        string refreshTokenHash,
        string ip,
        string userAgent,
        CancellationToken ct = default)
    {
        var session = Session.Create(
            userId,
            context.TenantId,
            context.TenantProductId,
            new AccessContext(context.AccessContext),
            refreshTokenHash,
            ip,
            userAgent,
            TimeSpan.FromMinutes(15));

        return Task.FromResult(session);
    }
}

