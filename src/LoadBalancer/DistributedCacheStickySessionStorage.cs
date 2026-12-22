using Microsoft.Extensions.Caching.Distributed;
using Newtonsoft.Json;
using Ocelot.Infrastructure.Extensions;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Values;

namespace Ocelot.LoadBalancer;

#nullable enable

public class DistributedCacheStickySessionStorage : ILoadBalancerStickySessionStorage
{
    private readonly IDistributedCache _cache;

    public DistributedCacheStickySessionStorage(IDistributedCache cache)
        => _cache = cache;

    public async Task<StickySession?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        var cacheKey = StickySession.CreateKey(key);
        var json = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (json.IsEmpty())
            return null;

        var payload = JsonConvert.DeserializeObject<StickySessionPayload>(json!);
        return payload == null ? null
            : new StickySession(
                new ServiceHostAndPort(payload.Host, payload.Port, payload.Scheme),
                payload.ExpiryUtc, key);
    }

    public async Task SetAsync(string key, StickySession session, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        if (expiration <= TimeSpan.Zero)
        {
            await RemoveAsync(key, cancellationToken);
            return;
        }

        var service = session.HostAndPort;
        var payload = new StickySessionPayload(service.DownstreamHost, service.DownstreamPort, service.Scheme, session.Expiry);
        var options = new DistributedCacheEntryOptions().SetAbsoluteExpiration(expiration);
        await _cache.SetStringAsync(StickySession.CreateKey(key),
            JsonConvert.SerializeObject(payload), options, cancellationToken);
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        => _cache.RemoveAsync(StickySession.CreateKey(key), cancellationToken);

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
