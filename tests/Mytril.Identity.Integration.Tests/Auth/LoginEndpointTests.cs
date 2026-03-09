using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mytril.Identity.Integration.Tests.Fixtures;

namespace Mytril.Identity.Integration.Tests.Auth;

public sealed class LoginEndpointTests(IdentityWebApplicationFactory factory) : IClassFixture<IdentityWebApplicationFactory>
{
    [Fact]
    public async Task POST_Login_WithValidCredentials_Returns200WithTokens()
    {
        var client = factory.CreateClient();
        var body = new
        {
            email = "admin@test.com",
            password = "Teste@1234",
            tenantId = factory.SeedTenantId,
            tenantProductId = factory.SeedProductId,
            accessContext = "portal"
        };

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.False(string.IsNullOrWhiteSpace(json!.RootElement.GetProperty("accessToken").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("refreshToken").GetString()));
    }

    [Fact]
    public async Task POST_Login_WithWrongPassword_Returns401()
    {
        var client = factory.CreateClient();
        var body = new
        {
            email = "admin@test.com",
            password = "WrongPass@1",
            tenantId = factory.SeedTenantId,
            tenantProductId = factory.SeedProductId,
            accessContext = "portal"
        };

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", body);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.Equal("AUTH_INVALID_CREDENTIALS", error!.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task POST_Refresh_WithValidToken_RotatesToken()
    {
        var client = factory.CreateClient();
        var login = await LoginAsync(client);
        var firstRefresh = login!.RootElement.GetProperty("refreshToken").GetString();

        var response = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = firstRefresh });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tokens = await response.Content.ReadFromJsonAsync<JsonDocument>();
        var newRefresh = tokens!.RootElement.GetProperty("refreshToken").GetString();
        Assert.NotEqual(firstRefresh, newRefresh);
    }

    [Fact]
    public async Task POST_Refresh_WithReuseDetected_Returns401()
    {
        var client = factory.CreateClient();
        var login = await LoginAsync(client);
        var firstRefresh = login!.RootElement.GetProperty("refreshToken").GetString();

        await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = firstRefresh });
        var reuseResponse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = firstRefresh });

        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);
    }

    private async Task<JsonDocument?> LoginAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@test.com",
            password = "Teste@1234",
            tenantId = factory.SeedTenantId,
            tenantProductId = factory.SeedProductId,
            accessContext = "portal"
        });

        return await response.Content.ReadFromJsonAsync<JsonDocument>();
    }
}

