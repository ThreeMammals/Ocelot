namespace Ocelot.Configuration.File;

public class FileGlobalConfiguration
{
    public FileGlobalConfiguration()
    {
        AuthenticationOptions = new();
        BaseUrl = default;
        CacheOptions = default;
        DownstreamHeaderTransform = new Dictionary<string, string>();
        DownstreamHosts = new Dictionary<string, FileHostAndPort>();
        DownstreamHttpVersion = default;
        DownstreamHttpVersionPolicy = default;
        DownstreamScheme = default;
        HttpHandlerOptions = new();
        LoadBalancerOptions = default;
        Metadata = default;
        MetadataOptions = new();
        QoSOptions = default;
        RateLimitOptions = default;
        RequestIdKey = default;
        SecurityOptions = new();
        ServiceDiscoveryProvider = new();
        Timeout = null;
        UpstreamHeaderTransform = new Dictionary<string, string>();
        UpstreamHttpMethod = [];
    }

    public FileGlobalAuthenticationOptions AuthenticationOptions { get; set; }
    public string BaseUrl { get; set; }
    public FileGlobalCacheOptions CacheOptions { get; set; }
    public IDictionary<string, string> DownstreamHeaderTransform { get; set; }

    /// <summary>Named downstream hosts (aliases) which static routes can reference from the <see cref="FileRoute.DownstreamHostAndPorts"/> collection.</summary>
    /// <remarks>A route references an alias by using its name in braces as the whole <see cref="FileHostAndPort.Host"/> value, for example <c>{ServiceA}</c>.</remarks>
    /// <value>An <see cref="IDictionary{TKey, TValue}"/> object, where the key is the alias name and the value is the <see cref="FileHostAndPort"/> definition.</value>
    public IDictionary<string, FileHostAndPort> DownstreamHosts { get; set; }
    public string DownstreamHttpVersion { get; set; }
    public string DownstreamHttpVersionPolicy { get; set; }
    public string DownstreamScheme { get; set; }
    public FileDynamicRoutingOptions DynamicRouting { get; set; }
    public FileGlobalHttpHandlerOptions HttpHandlerOptions { get; set; }
    public FileGlobalLoadBalancerOptions LoadBalancerOptions { get; set; }
    public IDictionary<string, string> Metadata { get; set; }
    public FileMetadataOptions MetadataOptions { get; set; }
    public FileGlobalQoSOptions QoSOptions { get; set; }
    public FileGlobalRateLimitByHeaderRule RateLimitOptions { get; set; }
    public string RequestIdKey { get; set; }
    public FileSecurityOptions SecurityOptions { get; set; }
    public FileServiceDiscoveryProvider ServiceDiscoveryProvider { get; set; }

    /// <summary>Explicit timeout value which overrides default <see cref="DownstreamRoute.DefaultTimeoutSeconds"/>.</summary>
    /// <remarks>Notes:
    /// <list type="bullet">
    ///   <item><see cref="DownstreamRoute.Timeout"/> is the consumer of this property.</item>
    ///   <item><see cref="DownstreamRoute.DefaultTimeoutSeconds"/> implicitly overrides this property if not defined (null).</item>
    ///   <item><see cref="QoSOptions.Timeout"/> explicitly overrides this property if QoS is enabled.</item>
    /// </list>
    /// </remarks>
    /// <value>A <see cref="Nullable{T}"/> (T is <see cref="int"/>) value, in seconds.</value>
    public int? Timeout { get; set; }
    public IDictionary<string, string> UpstreamHeaderTransform { get; set; }
    public HashSet<string> UpstreamHttpMethod { get; set; }
}
