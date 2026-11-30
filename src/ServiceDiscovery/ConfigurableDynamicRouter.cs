using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ocelot.Configuration.File;

namespace Ocelot.ServiceDiscovery;

public sealed class ConfigurableDynamicRouter : IUrlPathDynamicRouting, IDisposable
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IOptionsMonitor<FileGlobalConfiguration> _options;
    private readonly ConcurrentDictionary<Type, Lazy<IDynamicRouting>> _routers = new();

    public ConfigurableDynamicRouter(
        IServiceProvider serviceProvider,
        IOptionsMonitor<FileGlobalConfiguration> options)
    {
        _serviceProvider = serviceProvider;
        _options = options;
    }

    public HttpRequest Request => Current.Request;

    public string GetDownstreamPath()
        => Current.GetDownstreamPath();

    public string GetDownstreamPath(string upstreamUrlPath)
        => Current is IUrlPathDynamicRouting routing
            ? routing.GetDownstreamPath(upstreamUrlPath)
            : Current.GetDownstreamPath();

    public ServiceInfo GetServiceName()
        => Current.GetServiceName();

    public ServiceInfo GetServiceName(string upstreamUrlPath)
        => Current is IUrlPathDynamicRouting routing
            ? routing.GetServiceName(upstreamUrlPath)
            : Current.GetServiceName();

    public object SetServiceName(object state, ServiceInfo service)
        => Current.SetServiceName(state, service);

    public void Dispose()
    {
        foreach (var router in _routers.Values
                     .Where(lazy => lazy.IsValueCreated)
                     .Select(lazy => lazy.Value))
        {
            (router as IDisposable)?.Dispose();
        }
    }

    private IDynamicRouting Current
    {
        get
        {
            var router = _options.CurrentValue.DynamicRouting?.Router;
            Type routerType = typeof(UrlPathDynamicRouter);
            if (router is not null
                && !DynamicRoutingType.TryResolve(router, out routerType))
            {
                throw new InvalidOperationException(
                    $"Dynamic routing type '{router}' could not be resolved.");
            }

            return _routers.GetOrAdd(
                    routerType,
                    type => new Lazy<IDynamicRouting>(
                        () => (IDynamicRouting)ActivatorUtilities.CreateInstance(
                            _serviceProvider, type),
                        LazyThreadSafetyMode.ExecutionAndPublication))
                .Value;
        }
    }
}
