namespace Mytril.Identity.Infrastructure.Cache;

public interface IRateLimitService
{
    Task<bool> IsAllowedAsync(string key, int maxRequests, TimeSpan window, CancellationToken ct = default);
}

