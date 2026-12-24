using Ocelot.Values;

namespace Ocelot.LoadBalancer;

public class StickySession
{
  public static string CreateKey(string key) => $"Ocelot:StickySession:{key}";

  public StickySession(ServiceHostAndPort hostAndPort, DateTime expiry, string key)
    {
        HostAndPort = hostAndPort;
        Expiry = expiry;
        Key = key;
    }

    public ServiceHostAndPort HostAndPort { get; }

    public DateTime Expiry { get; }

    public string Key { get; }
}
