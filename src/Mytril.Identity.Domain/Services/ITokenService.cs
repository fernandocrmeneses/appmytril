using System.Security.Claims;

namespace Mytril.Identity.Domain.Services;

public interface ITokenService
{
    string GenerateAccessToken(AuthorizationContext context);
    string GenerateRefreshToken();
    string HashRefreshToken(string raw);
    ClaimsPrincipal? ValidateAccessToken(string token);
}
