namespace Ocelot.LoadBalancer.Interfaces;

public interface ILoadBalancerStickySessionStorage
{
    bool TryGetSession(string key, out StickySession session);
    void SetSession(string key, StickySession session, TimeSpan expiration);
    bool TryRemove(string key, out StickySession session);
}
