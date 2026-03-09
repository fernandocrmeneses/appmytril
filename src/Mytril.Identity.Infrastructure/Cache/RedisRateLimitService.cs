using StackExchange.Redis;

namespace Mytril.Identity.Infrastructure.Cache;

public sealed class RedisRateLimitService(IConnectionMultiplexer redis) : IRateLimitService
{
    public async Task<bool> IsAllowedAsync(string key, int maxRequests, TimeSpan window, CancellationToken ct = default)
    {
        var db = redis.GetDatabase();
        var value = await db.StringIncrementAsync(key);
        if (value == 1)
            await db.KeyExpireAsync(key, window);

        return value <= maxRequests;
    }
}

