using Mytril.Identity.Application.DTOs;

namespace Mytril.Identity.Application.UseCases.Login;

public record LoginResult(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    string TokenType,
    UserDto User,
    AuthContextDto Context
);
