using Microsoft.Extensions.Caching.Memory;
using Ocelot.LoadBalancer.Interfaces;

namespace Ocelot.LoadBalancer;

public class MemoryCacheStickySessionStorage : ILoadBalancerStickySessionStorage
{
    private const string CacheKeyPrefix = "Ocelot:StickySession:";
    private readonly IMemoryCache _memoryCache;

    public MemoryCacheStickySessionStorage(IMemoryCache memoryCache)
        => _memoryCache = memoryCache;

    public bool TryGetSession(string key, out StickySession session)
        => _memoryCache.TryGetValue(GetCacheKey(key), out session);

    public void SetSession(string key, StickySession session, TimeSpan expiration)
    {
        var cacheKey = GetCacheKey(key);
        if (expiration <= TimeSpan.Zero)
        {
            _memoryCache.Remove(cacheKey);
            return;
        }

        _memoryCache.Set(
            cacheKey,
            session,
            new MemoryCacheEntryOptions().SetAbsoluteExpiration(expiration));
    }

    public bool TryRemove(string key, out StickySession session)
    {
        var cacheKey = GetCacheKey(key);
        if (!_memoryCache.TryGetValue(cacheKey, out session))
        {
            return false;
        }

        _memoryCache.Remove(cacheKey);
        return true;
    }

    private static string GetCacheKey(string key) => $"{CacheKeyPrefix}{key}";
}
