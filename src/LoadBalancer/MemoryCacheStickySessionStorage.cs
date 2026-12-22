using Microsoft.Extensions.Caching.Memory;
using Ocelot.LoadBalancer.Interfaces;

namespace Ocelot.LoadBalancer;

#nullable enable

public class MemoryCacheStickySessionStorage : ILoadBalancerStickySessionStorage
{
    private readonly IMemoryCache _memoryCache;

    public MemoryCacheStickySessionStorage(IMemoryCache memoryCache)
        => _memoryCache = memoryCache;

    public Task<StickySession?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _memoryCache.TryGetValue(StickySessionStorageKeys.Create(key), out StickySession? session);
        return Task.FromResult(session);
    }

    public Task SetAsync(string key, StickySession session, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var cacheKey = StickySessionStorageKeys.Create(key);
        if (expiration <= TimeSpan.Zero)
        {
            _memoryCache.Remove(cacheKey);
            return Task.CompletedTask;
        }

        _memoryCache.Set(
            cacheKey,
            session,
            new MemoryCacheEntryOptions().SetAbsoluteExpiration(expiration));
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _memoryCache.Remove(StickySessionStorageKeys.Create(key));
        return Task.CompletedTask;
    }
}
