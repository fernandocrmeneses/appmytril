namespace Mytril.Identity.Api.Options;

public sealed class RateLimitOptions
{
    public int LoginMaxRequests { get; set; } = 30;
    public int LoginWindowSeconds { get; set; } = 60;
    public int ResendConfirmationMaxRequests { get; set; } = 3;
    public int ResendConfirmationWindowSeconds { get; set; } = 600;
}

