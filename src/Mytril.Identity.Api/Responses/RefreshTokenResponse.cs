using Mytril.Identity.Application.UseCases.RefreshToken;

namespace Mytril.Identity.Api.Responses;

public sealed class RefreshTokenResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public string RefreshToken { get; init; } = string.Empty;
    public int ExpiresIn { get; init; }
    public string TokenType { get; init; } = "Bearer";

    public static RefreshTokenResponse From(RefreshTokenResult result) =>
        new()
        {
            AccessToken = result.AccessToken,
            RefreshToken = result.RefreshToken,
            ExpiresIn = result.ExpiresIn,
            TokenType = result.TokenType
        };
}

