namespace Mytril.Identity.Infrastructure.Security;

public sealed class JwtOptions
{
    public string SigningKey { get; set; } = "dev-signing-key-change-this-at-least-32-characters";
    public string Issuer { get; set; } = "mytril-identity";
    public int AccessTokenTtlMinutes { get; set; } = 15;
}

