namespace Mytril.Identity.Application.DTOs;

public record TokenPairDto(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    string TokenType
);
