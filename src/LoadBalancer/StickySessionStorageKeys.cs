namespace Ocelot.LoadBalancer;

internal static class StickySessionStorageKeys
{
    private const string Prefix = "Ocelot:StickySession:";

    public static string Create(string key) => $"{Prefix}{key}";
}
