using DotNet.Testcontainers.Builders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.ValueObjects;
using Mytril.Identity.Infrastructure.Persistence;
using Mytril.Identity.Infrastructure.Security;
using Testcontainers.PostgreSql;

namespace Mytril.Identity.Integration.Tests.Fixtures;

public sealed class IdentityWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16")
        .WithDatabase("identity_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public string SeedTenantId { get; private set; } = string.Empty;
    public string SeedProductId { get; private set; } = string.Empty;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<IdentityDbContext>>();
            services.AddDbContext<IdentityDbContext>(opts => opts.UseNpgsql(_postgres.GetConnectionString()));
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await db.Database.EnsureCreatedAsync();
        await SeedTestDataAsync(db);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _postgres.DisposeAsync();
        Dispose();
    }

    private async Task SeedTestDataAsync(IdentityDbContext db)
    {
        var tenant = Tenant.Create("Acme", "acme");
        var user = User.Create("Admin", new Email("admin@test.com"), new Argon2PasswordService().Hash("Teste@1234"));
        user.ConfirmEmail();

        var tenantProductId = Guid.NewGuid();
        var role = Role.Create("admin", tenant.Id);
        var permission = Permission.Create("users.read");

        db.Tenants.Add(tenant);
        db.Users.Add(user);
        db.UserTenants.Add(UserTenant.Create(user.Id, tenant.Id));
        db.UserTenantProducts.Add(UserTenantProduct.Create(user.Id, tenantProductId, "portal"));
        db.Roles.Add(role);
        db.Permissions.Add(permission);
        db.UserRoleAssignments.Add(UserRoleAssignment.Create(user.Id, role.Id, tenantProductId, "portal"));
        await db.SaveChangesAsync();

        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO role_permissions (role_id, permission_id) VALUES ({0}, {1})",
            role.Id, permission.Id);
        await db.SaveChangesAsync();

        SeedTenantId = tenant.Id.ToString();
        SeedProductId = tenantProductId.ToString();
    }
}
