namespace Ocelot.LoadBalancer.Interfaces;

#nullable enable

public interface ILoadBalancerStickySessionStorage
{
    Task<StickySession?> GetAsync(string key, CancellationToken cancellationToken = default);

    Task SetAsync(string key, StickySession session, TimeSpan expiration, CancellationToken cancellationToken = default);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
