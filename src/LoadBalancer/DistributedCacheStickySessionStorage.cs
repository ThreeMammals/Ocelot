using Microsoft.Extensions.Caching.Distributed;
using Newtonsoft.Json;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Values;

namespace Ocelot.LoadBalancer;

#nullable enable

public class DistributedCacheStickySessionStorage : ILoadBalancerStickySessionStorage
{
    private readonly IDistributedCache _distributedCache;

    public DistributedCacheStickySessionStorage(IDistributedCache distributedCache)
        => _distributedCache = distributedCache;

    public async Task<StickySession?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        var cacheKey = StickySessionStorageKeys.Create(key);
        var json = await _distributedCache.GetStringAsync(cacheKey, cancellationToken);
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        var payload = JsonConvert.DeserializeObject<StickySessionPayload>(json);
        return payload == null
            ? null
            : new StickySession(
                new ServiceHostAndPort(payload.Host, payload.Port, payload.Scheme),
                payload.ExpiryUtc,
                key);
    }

    public async Task SetAsync(string key, StickySession session, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        if (expiration <= TimeSpan.Zero)
        {
            await RemoveAsync(key, cancellationToken);
            return;
        }

        var payload = new StickySessionPayload(
            session.HostAndPort.DownstreamHost,
            session.HostAndPort.DownstreamPort,
            session.HostAndPort.Scheme,
            session.Expiry);
        var options = new DistributedCacheEntryOptions()
            .SetAbsoluteExpiration(expiration);
        await _distributedCache.SetStringAsync(
            StickySessionStorageKeys.Create(key),
            JsonConvert.SerializeObject(payload),
            options,
            cancellationToken);
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        => _distributedCache.RemoveAsync(StickySessionStorageKeys.Create(key), cancellationToken);

    private sealed class StickySessionPayload
    {
        [JsonConstructor]
        public StickySessionPayload(string host, int port, string? scheme, DateTime expiryUtc)
        {
            Host = host;
            Port = port;
            Scheme = scheme;
            ExpiryUtc = expiryUtc;
        }

        public string Host { get; }
        public int Port { get; }
        public string? Scheme { get; }
        public DateTime ExpiryUtc { get; }
    }
}
