using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Mytril.Identity.Api.Options;
using Mytril.Identity.Api.Requests;
using Mytril.Identity.Api.Responses;
using Mytril.Identity.Application.Contracts;
using Mytril.Identity.Application.UseCases.ConfirmEmail;
using Mytril.Identity.Application.UseCases.GetMe;
using Mytril.Identity.Application.UseCases.Login;
using Mytril.Identity.Application.UseCases.Logout;
using Mytril.Identity.Application.UseCases.RefreshToken;
using Mytril.Identity.Application.UseCases.ResendConfirmation;
using Mytril.Identity.Infrastructure.Cache;
using Mytril.Identity.Infrastructure.Persistence;

namespace Mytril.Identity.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(
    IUseCase<LoginCommand, LoginResult> loginUseCase,
    IUseCase<RefreshTokenCommand, RefreshTokenResult> refreshTokenUseCase,
    IUseCase<LogoutCommand> logoutUseCase,
    IUseCase<GetMeQuery, GetMeResult> getMeUseCase,
    IUseCase<ConfirmEmailCommand> confirmEmailUseCase,
    IUseCase<ResendConfirmationCommand> resendConfirmationUseCase,
    IdentityDbContext dbContext,
    IRateLimitService rateLimitService,
    IOptions<RateLimitOptions> rateLimitOptions) : ControllerBase
{
    private readonly RateLimitOptions _rateLimit = rateLimitOptions.Value;

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var ip = GetIpAddress();
        var allowed = await rateLimitService.IsAllowedAsync(
            $"rl:login:{ip}:{request.Email.ToLowerInvariant()}",
            _rateLimit.LoginMaxRequests,
            TimeSpan.FromSeconds(_rateLimit.LoginWindowSeconds),
            ct);

        if (!allowed)
            return StatusCode(StatusCodes.Status429TooManyRequests, new ErrorResponse
            {
                Code = "RATE_LIMIT_EXCEEDED",
                Message = "Too many requests."
            });

        var cmd = new LoginCommand(
            request.Email,
            request.Password,
            request.TenantId,
            request.TenantProductId,
            request.AccessContext,
            ip,
            GetUserAgent());

        var result = await loginUseCase.ExecuteAsync(cmd, ct);
        await dbContext.SaveChangesAsync(ct);

        return Ok(LoginResponse.From(result));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<RefreshTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var cmd = new RefreshTokenCommand(request.RefreshToken, GetIpAddress(), GetUserAgent());
        var result = await refreshTokenUseCase.ExecuteAsync(cmd, ct);
        await dbContext.SaveChangesAsync(ct);

        return Ok(RefreshTokenResponse.From(result));
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        await logoutUseCase.ExecuteAsync(new LogoutCommand(request.RefreshToken), ct);
        await dbContext.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<MeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(subject, out var userId))
            return Unauthorized(new ErrorResponse { Code = "AUTH_INVALID_CREDENTIALS", Message = "Invalid credentials." });

        var result = await getMeUseCase.ExecuteAsync(new GetMeQuery(userId), ct);
        return Ok(MeResponse.From(result));
    }

    [HttpPost("email/confirm")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest request, CancellationToken ct)
    {
        await confirmEmailUseCase.ExecuteAsync(new ConfirmEmailCommand(request.Token), ct);
        await dbContext.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("email/resend-confirmation")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResendConfirmation([FromBody] ResendConfirmationRequest request, CancellationToken ct)
    {
        var ip = GetIpAddress();
        var allowed = await rateLimitService.IsAllowedAsync(
            $"rl:resend:{ip}:{request.Email.ToLowerInvariant()}",
            _rateLimit.ResendConfirmationMaxRequests,
            TimeSpan.FromSeconds(_rateLimit.ResendConfirmationWindowSeconds),
            ct);

        if (!allowed)
            return StatusCode(StatusCodes.Status429TooManyRequests, new ErrorResponse
            {
                Code = "RATE_LIMIT_EXCEEDED",
                Message = "Too many requests."
            });

        await resendConfirmationUseCase.ExecuteAsync(new ResendConfirmationCommand(request.Email), ct);
        await dbContext.SaveChangesAsync(ct);

        return Ok(new { message = "If the account exists, a confirmation email has been sent." });
    }

    private string GetIpAddress() =>
        HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

    private string GetUserAgent() =>
        HttpContext.Request.Headers.UserAgent.FirstOrDefault() ?? "unknown";
}
