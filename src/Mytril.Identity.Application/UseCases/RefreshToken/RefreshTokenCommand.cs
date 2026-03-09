namespace Mytril.Identity.Application.UseCases.RefreshToken;

public record RefreshTokenCommand(
    string RefreshToken,
    string IpAddress,
    string UserAgent
);
