using System.Diagnostics;
using Mytril.Identity.Application.Contracts;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Events;
using Mytril.Identity.Domain.Exceptions;
using Mytril.Identity.Domain.Ports;
using Mytril.Identity.Domain.Repositories;
using Mytril.Identity.Domain.Services;

namespace Mytril.Identity.Application.UseCases.RefreshToken;

public sealed class RefreshTokenUseCase(
    ISessionRepository sessionRepo,
    IUserRepository userRepo,
    IAuthorizationResolver authResolver,
    ITokenService tokenService,
    IEventPublisher eventPublisher
) : IUseCase<RefreshTokenCommand, RefreshTokenResult>
{
    public async Task<RefreshTokenResult> ExecuteAsync(RefreshTokenCommand cmd, CancellationToken ct = default)
    {
        var hash = tokenService.HashRefreshToken(cmd.RefreshToken);

        var session = await sessionRepo.FindByRefreshTokenHashAsync(hash, ct);

        if (session is not null && !session.IsActive)
        {
            await sessionRepo.RevokeAllByUserAsync(session.UserId, ct);
            await eventPublisher.PublishAsync(new TokenReuseDetectedEvent(
                session.UserId, session.Id, cmd.IpAddress,
                Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString()), ct);
            throw new TokenReuseException();
        }

        if (session is null || !session.IsActive)
            throw new InvalidCredentialsException();

        var user = await userRepo.FindByIdAsync(session.UserId, ct)
            ?? throw new InvalidCredentialsException();
        user.EnsureCanAuthenticate();

        var authContext = await authResolver.ResolveAsync(
            session.UserId, session.TenantId, session.TenantProductId,
            session.AccessContext.Value, ct);

        var newAccessToken = tokenService.GenerateAccessToken(authContext);
        var newRawRefresh = tokenService.GenerateRefreshToken();
        var newHash = tokenService.HashRefreshToken(newRawRefresh);

        var oldSessionId = session.Id;
        session.Revoke();
        await sessionRepo.UpdateAsync(session, ct);

        var newSession = Session.Create(
            session.UserId, session.TenantId, session.TenantProductId,
            session.AccessContext, newHash, cmd.IpAddress, cmd.UserAgent,
            TimeSpan.FromMinutes(15));
        await sessionRepo.AddAsync(newSession, ct);

        await eventPublisher.PublishAsync(new TokenRotatedEvent(
            session.UserId, session.TenantId, session.TenantProductId,
            session.AccessContext.Value, oldSessionId, newSession.Id,
            cmd.IpAddress, Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString()), ct);

        return new RefreshTokenResult(newAccessToken, newRawRefresh, 900, "Bearer");
    }
}
