using Mytril.Identity.Application.UseCases.Login;

namespace Mytril.Identity.Api.Responses;

public sealed class LoginResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public string RefreshToken { get; init; } = string.Empty;
    public int ExpiresIn { get; init; }
    public string TokenType { get; init; } = "Bearer";
    public UserResponse User { get; init; } = new();
    public AuthContextResponse Context { get; init; } = new();

    public static LoginResponse From(LoginResult result) =>
        new()
        {
            AccessToken = result.AccessToken,
            RefreshToken = result.RefreshToken,
            ExpiresIn = result.ExpiresIn,
            TokenType = result.TokenType,
            User = new UserResponse
            {
                Id = result.User.Id,
                Name = result.User.Name,
                Email = result.User.Email,
                Status = result.User.Status.ToString(),
                EmailConfirmed = result.User.EmailConfirmed,
                LastLoginAt = result.User.LastLoginAt
            },
            Context = new AuthContextResponse
            {
                TenantId = result.Context.TenantId,
                TenantSlug = result.Context.TenantSlug,
                TenantProductId = result.Context.TenantProductId,
                AccessContext = result.Context.AccessContext,
                Roles = result.Context.Roles,
                Permissions = result.Context.Permissions
            }
        };
}

public sealed class UserResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public bool EmailConfirmed { get; init; }
    public DateTime? LastLoginAt { get; init; }
}

public sealed class AuthContextResponse
{
    public Guid TenantId { get; init; }
    public string TenantSlug { get; init; } = string.Empty;
    public Guid TenantProductId { get; init; }
    public string AccessContext { get; init; } = string.Empty;
    public IReadOnlyList<string> Roles { get; init; } = [];
    public IReadOnlyList<string> Permissions { get; init; } = [];
}

