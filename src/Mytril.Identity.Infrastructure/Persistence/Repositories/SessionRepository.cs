using Microsoft.EntityFrameworkCore;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Repositories;

namespace Mytril.Identity.Infrastructure.Persistence.Repositories;

public sealed class SessionRepository(IdentityDbContext dbContext) : ISessionRepository
{
    public async Task AddAsync(Session session, CancellationToken ct = default) =>
        await dbContext.Sessions.AddAsync(session, ct);

    public Task<Session?> FindByRefreshTokenHashAsync(string hash, CancellationToken ct = default) =>
        dbContext.Sessions.FirstOrDefaultAsync(x => x.RefreshTokenHash == hash, ct);

    public Task UpdateAsync(Session session, CancellationToken ct = default)
    {
        dbContext.Sessions.Update(session);
        return Task.CompletedTask;
    }

    public async Task RevokeAllByUserAsync(Guid userId, CancellationToken ct = default)
    {
        var sessions = await dbContext.Sessions
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var session in sessions)
            session.Revoke();
    }
}

