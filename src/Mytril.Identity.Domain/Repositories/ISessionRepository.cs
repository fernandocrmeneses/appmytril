using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Domain.Repositories;

public interface ISessionRepository
{
    Task AddAsync(Session session, CancellationToken ct = default);
    Task<Session?> FindByRefreshTokenHashAsync(string hash, CancellationToken ct = default);
    Task UpdateAsync(Session session, CancellationToken ct = default);
    Task RevokeAllByUserAsync(Guid userId, CancellationToken ct = default);
}
