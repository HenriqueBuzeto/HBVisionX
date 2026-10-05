namespace OticaSaas.Api.Common;

using System;
using Microsoft.Extensions.Caching.Memory;

public sealed class PublicTrackingRateLimiter
{
    private readonly IMemoryCache _cache;

    public PublicTrackingRateLimiter(IMemoryCache cache)
    {
        _cache = cache;
    }

    public bool TryConsume(string key, int limit, TimeSpan window)
    {
        if (string.IsNullOrWhiteSpace(key)) return true;

        var now = DateTimeOffset.UtcNow;
        var entry = _cache.GetOrCreate(key, e =>
        {
            e.AbsoluteExpirationRelativeToNow = window;
            return new Bucket { Count = 0, FirstSeenAt = now };
        });

        lock (entry)
        {
            if (entry.Count >= limit) return false;
            entry.Count += 1;
            return true;
        }
    }

    private sealed class Bucket
    {
        public int Count { get; set; }
        public DateTimeOffset FirstSeenAt { get; set; }
    }
}
