namespace Ocelot.Configuration.File;

public class FileLoadBalancerOptions
{
    public FileLoadBalancerOptions()
    { }

    public FileLoadBalancerOptions(string type)
        : this()
    {
        Type = type;
    }

    public FileLoadBalancerOptions(FileLoadBalancerOptions from)
    {
        ConnectionRefusedCooldown = from.ConnectionRefusedCooldown;
        Expiry = from.Expiry;
        Key = from.Key;
        Type = from.Type;
    }

    /// <summary>Time in milliseconds for RoundRobin to skip an endpoint after a refused connection. Disabled by default.</summary>
    public int? ConnectionRefusedCooldown { get; set; }
    public int? Expiry { get; set; }
    public string Key { get; set; }
    public string Type { get; set; }
}
