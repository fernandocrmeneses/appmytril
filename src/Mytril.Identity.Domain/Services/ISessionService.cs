using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Domain.Services;

public interface ISessionService
{
    Task<Session> CreateSessionAsync(
        Guid userId, AuthorizationContext context,
        string refreshTokenHash, string ip, string userAgent,
        CancellationToken ct = default);
}
