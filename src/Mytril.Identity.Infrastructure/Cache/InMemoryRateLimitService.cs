using System.Collections.Concurrent;

namespace Mytril.Identity.Infrastructure.Cache;

public sealed class InMemoryRateLimitService : IRateLimitService
{
    private readonly ConcurrentDictionary<string, CounterState> _counters = new();

    public Task<bool> IsAllowedAsync(string key, int maxRequests, TimeSpan window, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var state = _counters.AddOrUpdate(
            key,
            _ => new CounterState(1, now.Add(window)),
            (_, existing) =>
            {
                if (existing.WindowEndUtc <= now)
                    return new CounterState(1, now.Add(window));

                return existing with { Count = existing.Count + 1 };
            });

        return Task.FromResult(state.Count <= maxRequests);
    }

    private sealed record CounterState(int Count, DateTime WindowEndUtc);
}

