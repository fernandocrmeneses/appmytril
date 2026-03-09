using System.Diagnostics;
using Mytril.Identity.Application.Contracts;
using Mytril.Identity.Domain.Events;
using Mytril.Identity.Domain.Ports;
using Mytril.Identity.Domain.Repositories;
using Mytril.Identity.Domain.Services;

namespace Mytril.Identity.Application.UseCases.Logout;

public sealed class LogoutUseCase(
    ISessionRepository sessionRepo,
    ITokenService tokenService,
    IEventPublisher eventPublisher
) : IUseCase<LogoutCommand>
{
    public async Task ExecuteAsync(LogoutCommand cmd, CancellationToken ct = default)
    {
        var hash = tokenService.HashRefreshToken(cmd.RefreshToken);
        var session = await sessionRepo.FindByRefreshTokenHashAsync(hash, ct);

        if (session is null || !session.IsActive) return;

        session.Revoke();
        await sessionRepo.UpdateAsync(session, ct);

        await eventPublisher.PublishAsync(new TokenRevokedEvent(
            session.UserId, session.Id, "logout",
            Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString()), ct);
    }
}
