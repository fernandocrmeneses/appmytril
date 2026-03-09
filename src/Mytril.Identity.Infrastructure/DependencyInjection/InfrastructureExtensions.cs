using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Mytril.Identity.Domain.Ports;
using Mytril.Identity.Domain.Repositories;
using Mytril.Identity.Domain.Services;
using Mytril.Identity.Infrastructure.Cache;
using Mytril.Identity.Infrastructure.Messaging;
using Mytril.Identity.Infrastructure.Persistence;
using Mytril.Identity.Infrastructure.Persistence.Repositories;
using Mytril.Identity.Infrastructure.Security;
using Mytril.Identity.Infrastructure.Services;
using StackExchange.Redis;

namespace Mytril.Identity.Infrastructure.DependencyInjection;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var postgres = configuration.GetConnectionString("Postgres")
            ?? "Host=localhost;Port=5432;Database=mytril_identity;Username=app;Password=secret";

        services.AddDbContext<IdentityDbContext>(options => options.UseNpgsql(postgres));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<IUserTenantRepository, UserTenantRepository>();
        services.AddScoped<IUserTenantProductRepository, UserTenantProductRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IClaimRepository, ClaimRepository>();
        services.AddScoped<IEmailConfirmationRepository, EmailConfirmationRepository>();
        services.AddScoped<ITenantRepository, TenantRepository>();

        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.AddScoped<IPasswordService, Argon2PasswordService>();
        services.AddScoped<ITokenService, JwtTokenProvider>();
        services.AddScoped<IAuthorizationResolver, AuthorizationResolver>();
        services.AddScoped<ISessionService, SessionService>();

        services.AddScoped<IEventPublisher, OutboxEventBus>();
        services.AddHostedService<OutboxDispatcher>();

        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnection));
            services.AddSingleton<IRateLimitService, RedisRateLimitService>();
        }
        else
        {
            services.AddSingleton<IRateLimitService, InMemoryRateLimitService>();
        }

        return services;
    }
}

