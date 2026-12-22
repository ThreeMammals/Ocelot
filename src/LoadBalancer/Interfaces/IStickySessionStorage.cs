namespace Ocelot.LoadBalancer.Interfaces;

public interface IStickySessionStorage
{
    bool TryGetSession(string key, out StickySession session);
    void SetSession(string key, StickySession session, TimeSpan expiration);
    bool TryRemove(string key, out StickySession session);
}
