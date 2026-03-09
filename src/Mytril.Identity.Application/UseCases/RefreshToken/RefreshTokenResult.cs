namespace Mytril.Identity.Application.UseCases.RefreshToken;

public record RefreshTokenResult(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    string TokenType
);
