namespace Mytril.Identity.Api.Requests;

public sealed class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

