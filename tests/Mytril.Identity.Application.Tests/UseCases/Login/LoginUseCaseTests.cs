using Mytril.Identity.Application.Tests.Fixtures;
using Mytril.Identity.Application.UseCases.Login;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Events;
using Mytril.Identity.Domain.Exceptions;
using Mytril.Identity.Domain.Ports;
using Mytril.Identity.Domain.Repositories;
using Mytril.Identity.Domain.Services;
using NSubstitute;

namespace Mytril.Identity.Application.Tests.UseCases.Login;

public sealed class LoginUseCaseTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IUserTenantRepository _userTenantRepo = Substitute.For<IUserTenantRepository>();
    private readonly IUserTenantProductRepository _userTenantProductRepo = Substitute.For<IUserTenantProductRepository>();
    private readonly IPasswordService _passwordService = Substitute.For<IPasswordService>();
    private readonly IAuthorizationResolver _authResolver = Substitute.For<IAuthorizationResolver>();
    private readonly ITokenService _tokenService = Substitute.For<ITokenService>();
    private readonly ISessionRepository _sessionRepo = Substitute.For<ISessionRepository>();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    private LoginUseCase CreateSut() => new(
        _userRepo,
        _userTenantRepo,
        _userTenantProductRepo,
        _passwordService,
        _authResolver,
        _tokenService,
        _sessionRepo,
        _eventPublisher);

    private static LoginCommand ValidCommand => new(
        "user@test.com",
        "Senha@123",
        Guid.NewGuid().ToString(),
        Guid.NewGuid().ToString(),
        "portal",
        "127.0.0.1",
        "TestAgent");

    [Fact]
    public async Task ExecuteAsync_WithValidCredentials_ReturnsTokenPair()
    {
        var user = UserTestFactory.CreateActive();
        var tenantId = Guid.Parse(ValidCommand.TenantId);
        var tenantProductId = Guid.Parse(ValidCommand.TenantProductId);

        _userRepo.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(user);
        _passwordService.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _userTenantRepo.FindActiveAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(UserTenantTestFactory.CreateActive(user.Id, tenantId));
        _userTenantProductRepo.FindActiveAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(UserTenantProductTestFactory.CreateActive(user.Id, tenantProductId));
        _authResolver.ResolveAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(AuthContextTestFactory.Create(user.Id, tenantId, tenantProductId));
        _tokenService.GenerateAccessToken(Arg.Any<AuthorizationContext>()).Returns("access.jwt");
        _tokenService.GenerateRefreshToken().Returns("raw-refresh");
        _tokenService.HashRefreshToken(Arg.Any<string>()).Returns("hashed");

        var result = await CreateSut().ExecuteAsync(ValidCommand);

        Assert.Equal("access.jwt", result.AccessToken);
        Assert.Equal("raw-refresh", result.RefreshToken);
        Assert.Equal("Bearer", result.TokenType);
        await _sessionRepo.Received(1).AddAsync(Arg.Any<Session>(), Arg.Any<CancellationToken>());
        await _eventPublisher.Received(1).PublishAsync(Arg.Any<IDomainEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserNotFound_ThrowsInvalidCredentialsException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => CreateSut().ExecuteAsync(ValidCommand));
    }

    [Fact]
    public async Task ExecuteAsync_WhenPasswordInvalid_ThrowsInvalidCredentialsException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(UserTestFactory.CreateActive());
        _passwordService.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => CreateSut().ExecuteAsync(ValidCommand));
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserInactive_ThrowsUserInactiveException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(UserTestFactory.CreateInactive());
        await Assert.ThrowsAsync<UserInactiveException>(() => CreateSut().ExecuteAsync(ValidCommand));
    }

    [Fact]
    public async Task ExecuteAsync_WhenEmailNotConfirmed_ThrowsEmailNotConfirmedException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(UserTestFactory.CreatePending());
        await Assert.ThrowsAsync<EmailNotConfirmedException>(() => CreateSut().ExecuteAsync(ValidCommand));
    }

    [Fact]
    public async Task ExecuteAsync_WhenNoTenantAccess_ThrowsNoTenantAccessException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(UserTestFactory.CreateActive());
        _passwordService.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _userTenantRepo.FindActiveAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((UserTenant?)null);

        await Assert.ThrowsAsync<NoTenantAccessException>(() => CreateSut().ExecuteAsync(ValidCommand));
    }

    [Fact]
    public async Task ExecuteAsync_WhenNoProductAccess_ThrowsNoProductAccessException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(UserTestFactory.CreateActive());
        _passwordService.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _userTenantRepo.FindActiveAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(UserTenantTestFactory.CreateActive());
        _userTenantProductRepo.FindActiveAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((UserTenantProduct?)null);

        await Assert.ThrowsAsync<NoProductAccessException>(() => CreateSut().ExecuteAsync(ValidCommand));
    }
}

