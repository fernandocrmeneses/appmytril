using System.Diagnostics;
using Mytril.Identity.Application.Contracts;
using Mytril.Identity.Application.DTOs;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Events;
using Mytril.Identity.Domain.Exceptions;
using Mytril.Identity.Domain.Ports;
using Mytril.Identity.Domain.Repositories;
using Mytril.Identity.Domain.Services;
using Mytril.Identity.Domain.ValueObjects;

namespace Mytril.Identity.Application.UseCases.Login;

public sealed class LoginUseCase(
    IUserRepository userRepo,
    IUserTenantRepository userTenantRepo,
    IUserTenantProductRepository userTenantProductRepo,
    IPasswordService passwordService,
    IAuthorizationResolver authResolver,
    ITokenService tokenService,
    ISessionRepository sessionRepo,
    IEventPublisher eventPublisher
) : IUseCase<LoginCommand, LoginResult>
{
    public async Task<LoginResult> ExecuteAsync(LoginCommand cmd, CancellationToken ct = default)
    {
        var user = await userRepo.FindByEmailAsync(cmd.Email, ct)
            ?? throw new InvalidCredentialsException();

        user.EnsureCanAuthenticate();

        if (!passwordService.Verify(cmd.Password, user.PasswordHash))
            throw new InvalidCredentialsException();

        var tenantId = Guid.Parse(cmd.TenantId);
        var tenantProductId = Guid.Parse(cmd.TenantProductId);

        _ = await userTenantRepo.FindActiveAsync(user.Id, tenantId, ct)
            ?? throw new NoTenantAccessException();

        _ = await userTenantProductRepo.FindActiveAsync(user.Id, tenantProductId, cmd.AccessContext, ct)
            ?? throw new NoProductAccessException();

        var authContext = await authResolver.ResolveAsync(user.Id, tenantId, tenantProductId, cmd.AccessContext, ct);

        var accessToken = tokenService.GenerateAccessToken(authContext);
        var rawRefreshToken = tokenService.GenerateRefreshToken();
        var refreshTokenHash = tokenService.HashRefreshToken(rawRefreshToken);

        var session = Session.Create(
            user.Id, tenantId, tenantProductId,
            new AccessContext(cmd.AccessContext),
            refreshTokenHash, cmd.IpAddress, cmd.UserAgent,
            TimeSpan.FromMinutes(15));
        await sessionRepo.AddAsync(session, ct);

        user.RecordLogin();
        await userRepo.UpdateAsync(user, ct);

        await eventPublisher.PublishAsync(new AuthLoginSuccessEvent(
            user.Id, tenantId, tenantProductId, cmd.AccessContext, cmd.IpAddress,
            TraceId: Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString()), ct);

        return new LoginResult(
            AccessToken: accessToken,
            RefreshToken: rawRefreshToken,
            ExpiresIn: 900,
            TokenType: "Bearer",
            User: UserDto.From(user),
            Context: AuthContextDto.From(authContext));
    }
}
