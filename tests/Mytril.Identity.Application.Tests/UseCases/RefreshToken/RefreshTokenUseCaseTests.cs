using Mytril.Identity.Application.Tests.Fixtures;
using Mytril.Identity.Application.UseCases.RefreshToken;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Events;
using Mytril.Identity.Domain.Exceptions;
using Mytril.Identity.Domain.Ports;
using Mytril.Identity.Domain.Repositories;
using Mytril.Identity.Domain.Services;
using Mytril.Identity.Domain.ValueObjects;
using NSubstitute;

namespace Mytril.Identity.Application.Tests.UseCases.RefreshToken;

public sealed class RefreshTokenUseCaseTests
{
    private readonly ISessionRepository _sessionRepo = Substitute.For<ISessionRepository>();
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IAuthorizationResolver _authResolver = Substitute.For<IAuthorizationResolver>();
    private readonly ITokenService _tokenService = Substitute.For<ITokenService>();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    private RefreshTokenUseCase CreateSut() => new(_sessionRepo, _userRepo, _authResolver, _tokenService, _eventPublisher);

    [Fact]
    public async Task ExecuteAsync_WithValidSession_RotatesToken()
    {
        var session = Session.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            new AccessContext("portal"),
            "old-hash",
            "127.0.0.1",
            "agent",
            TimeSpan.FromMinutes(15));

        var cmd = new RefreshTokenCommand("raw", "127.0.0.1", "agent");
        _tokenService.HashRefreshToken("raw").Returns("old-hash");
        _sessionRepo.FindByRefreshTokenHashAsync("old-hash", Arg.Any<CancellationToken>()).Returns(session);
        _userRepo.FindByIdAsync(session.UserId, Arg.Any<CancellationToken>()).Returns(UserTestFactory.CreateActive());
        _authResolver.ResolveAsync(session.UserId, session.TenantId, session.TenantProductId, "portal", Arg.Any<CancellationToken>())
            .Returns(AuthContextTestFactory.Create(session.UserId, session.TenantId, session.TenantProductId));
        _tokenService.GenerateAccessToken(Arg.Any<AuthorizationContext>()).Returns("access.jwt");
        _tokenService.GenerateRefreshToken().Returns("new-raw");
        _tokenService.HashRefreshToken("new-raw").Returns("new-hash");

        var result = await CreateSut().ExecuteAsync(cmd);

        Assert.Equal("access.jwt", result.AccessToken);
        Assert.Equal("new-raw", result.RefreshToken);
        await _sessionRepo.Received(1).UpdateAsync(Arg.Any<Session>(), Arg.Any<CancellationToken>());
        await _sessionRepo.Received(1).AddAsync(Arg.Any<Session>(), Arg.Any<CancellationToken>());
        await _eventPublisher.Received(1).PublishAsync(Arg.Any<TokenRotatedEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_WhenTokenReused_ThrowsTokenReuseException()
    {
        var session = Session.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            new AccessContext("portal"),
            "old-hash",
            "127.0.0.1",
            "agent",
            TimeSpan.FromMinutes(15));
        session.Revoke();

        _tokenService.HashRefreshToken("raw").Returns("old-hash");
        _sessionRepo.FindByRefreshTokenHashAsync("old-hash", Arg.Any<CancellationToken>()).Returns(session);

        await Assert.ThrowsAsync<TokenReuseException>(() =>
            CreateSut().ExecuteAsync(new RefreshTokenCommand("raw", "127.0.0.1", "agent")));

        await _sessionRepo.Received(1).RevokeAllByUserAsync(session.UserId, Arg.Any<CancellationToken>());
    }
}

