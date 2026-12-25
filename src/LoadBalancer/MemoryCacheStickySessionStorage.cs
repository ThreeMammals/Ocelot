using Microsoft.Extensions.Caching.Memory;
using Ocelot.LoadBalancer.Interfaces;

namespace Ocelot.LoadBalancer;

#nullable enable

public class MemoryCacheStickySessionStorage : ILoadBalancerStickySessionStorage
{
    private readonly IMemoryCache _cache;

    public MemoryCacheStickySessionStorage(IMemoryCache cache)
        => _cache = cache;

    public Task<StickySession?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _cache.TryGetValue(StickySession.CreateKey(key), out StickySession? session);
        return Task.FromResult(session);
    }

    public Task SetAsync(string key, StickySession session, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var cacheKey = StickySession.CreateKey(key);
        if (expiration <= TimeSpan.Zero)
        {
            _cache.Remove(cacheKey);
            return Task.CompletedTask;
        }

        _cache.Set(cacheKey, session, new MemoryCacheEntryOptions().SetAbsoluteExpiration(expiration));
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _cache.Remove(StickySession.CreateKey(key));
        return Task.CompletedTask;
    }
}
