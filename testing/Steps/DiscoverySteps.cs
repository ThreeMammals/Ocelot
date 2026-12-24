using Microsoft.Extensions.DependencyInjection;
using Ocelot.Configuration;
using Ocelot.Configuration.File;
using Ocelot.DependencyInjection;
using Ocelot.Infrastructure.Extensions;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.Metadata;
using Ocelot.ServiceDiscovery;
using Ocelot.Values;
using System.Runtime.CompilerServices;

namespace Ocelot.Testing.Steps;

public class DiscoverySteps : ConcurrentSteps
{
    public virtual string ServiceName([CallerMemberName] string? serviceName = null)
        => serviceName ?? GetType().Name;
    public virtual string ServiceNamespace()
        => GetType().Namespace?.Replace(UrlPathDynamicRouter.Dot, '_') ?? string.Empty;

    /// <summary>Dynamic Routing upstream path.</summary>
    public virtual string UpstreamPath(string path = "/", [CallerMemberName] string? serviceName = null, string? serviceNamespace = null)
        => UrlPathDynamicRouter.UpstreamPath(path, serviceName, serviceNamespace);

    public FileConfiguration GivenStaticRouting(Dictionary<string, IEnumerable<string>> services, params FileRoute[] routes)
    {
        services ??= [];
        routes ??= [];
        var c = GivenConfiguration(routes);
        c.GlobalConfiguration = new()
        {
            DownstreamScheme = Uri.UriSchemeHttp,
            ServiceDiscoveryProvider = new()
            {
                Type = nameof(DynamicRoutingDiscoveryProvider),
                Host = "doesn't matter for this provider", // it should not be empty due to DownstreamRouteProviderFactory.Get
                Port = 1, // see DownstreamRouteProviderFactory.IsServiceDiscovery
            },
            LoadBalancerOptions = new(nameof(RoundRobin)),
            Metadata = services.ToDictionary(x => x.Key, x => x.Value.Csv()),
        };
        return c;
    }

    public FileConfiguration GivenDynamicRouting(Dictionary<string, IEnumerable<string>> services, params FileDynamicRoute[] routes) => new()
    {
        DynamicRoutes = new(routes),
        GlobalConfiguration = new()
        {
            DownstreamScheme = Uri.UriSchemeHttp,
            ServiceDiscoveryProvider = new()
            {
                Type = nameof(DynamicRoutingDiscoveryProvider),
                Host = "doesn't matter for this provider", // it should not be empty due to DownstreamRouteProviderFactory.Get
                Port = 1, // see DownstreamRouteProviderFactory.IsServiceDiscovery
            },
            LoadBalancerOptions = new(nameof(RoundRobin)),
            Metadata = services.ToDictionary(x => x.Key, x => x.Value.Csv()),
        },
    };

    public virtual void GivenDiscoveryMetadata(FileRouteBase route, int[] ports)
        => route.Metadata = new Dictionary<string, string>()
        {
            { route.ServiceName, ports.Select(DownstreamUrl).Csv() },
        };

    protected static readonly ServiceDiscoveryFinderDelegate DynamicRoutingDiscoveryFinder = (services, config, route)
        => new DynamicRoutingDiscoveryProvider(services, config, route);
    public virtual void WithDiscovery(IServiceCollection services)
        => WithDiscoveryBuilder(services);
    public virtual IOcelotBuilder WithDiscoveryBuilder(IServiceCollection services) => services
        .AddSingleton(DynamicRoutingDiscoveryFinder)
        .AddOcelot();
}

public class DynamicRoutingDiscoveryProvider : IServiceDiscoveryProvider
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ServiceProviderConfiguration _config;
    private readonly DownstreamRoute _downstreamRoute;

    public DynamicRoutingDiscoveryProvider(IServiceProvider serviceProvider, ServiceProviderConfiguration config, DownstreamRoute downstreamRoute)
    {
        _serviceProvider = serviceProvider;
        _config = config;
        _downstreamRoute = downstreamRoute;
    }

    public string Name => _config.Type;

    public Task<IEnumerable<Service>> GetAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_downstreamRoute.MetadataOptions.Metadata.TryGetValue(_downstreamRoute.ServiceName, out var data)
            || data.IsEmpty())
            return Task.FromResult<IEnumerable<Service>>(new List<Service>());

        var urls = _downstreamRoute
            .GetMetadata<string[]>(_downstreamRoute.ServiceName)
            .Select(x => new Uri(x))
            .ToList();
        var services = urls
            .Select(url => new Service(
                name: _downstreamRoute.ServiceName,
                hostAndPort: new(url.Host, url.Port, url.Scheme.IfEmpty(_downstreamRoute.DownstreamScheme)),
                id: $"{_downstreamRoute.ServiceNamespace}.{_downstreamRoute.ServiceName}",
                version: DateTime.UtcNow.ToString("O"),
                tags: Enumerable.Empty<string>()))
            .ToList();
        return Task.FromResult<IEnumerable<Service>>(services);
    }
}
