using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ocelot.Configuration.File;
using Ocelot.Infrastructure.Extensions;
using System.Reflection;

namespace Ocelot.ServiceDiscovery;

public class DynamicRouterDispatcher : IUrlPathDynamicRouting, IDisposable
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IOptionsMonitor<FileGlobalConfiguration> _options;
    private readonly ConcurrentDictionary<Type, Lazy<IDynamicRouting>> _routers = new();

    public DynamicRouterDispatcher(IServiceProvider serviceProvider, IOptionsMonitor<FileGlobalConfiguration> options)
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
        var createdValues = _routers.Values
            .Where(lazy => lazy.IsValueCreated)
            .Select(lazy => lazy.Value);
        foreach (var router in createdValues)
        {
            (router as IDisposable)?.Dispose();
        }
        GC.SuppressFinalize(this);
    }

    protected virtual IDynamicRouting Current
    {
        get
        {
            var router = _options.CurrentValue.DynamicRouting?.Router;
            Type routerType = typeof(UrlPathDynamicRouter); // fallback default router type if none is specified or resolved
            if (router.IsNotEmpty() && !TryResolve(router, out routerType))
                throw new InvalidOperationException($"Dynamic routing type '{router}' could not be resolved.");

            return _routers
                .GetOrAdd(routerType, type => new(
                    () => (IDynamicRouting)ActivatorUtilities.CreateInstance(_serviceProvider, type),
                    LazyThreadSafetyMode.ExecutionAndPublication))
                .Value;
        }
    }

    protected virtual bool IsResolved(string name, out Type type)
        => TryResolve(name, out type);

    private static readonly Assembly Assembly = typeof(IDynamicRouting).Assembly;
    private static readonly string Namespace = typeof(IDynamicRouting).Namespace;

    public static bool TryResolve(string name, out Type type)
    {
        type = null;
        if (name.IsEmpty())
            return false;

        type = name.Contains(UrlPathDynamicRouter.Dot)
            ? AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(name, false, true))
                .FirstOrDefault(candidate => candidate is not null)
            : Assembly.GetType($"{Namespace}.{name}", false, true);

        return type is not null && type.IsClass && !type.IsAbstract
            && type != typeof(DynamicRouterDispatcher)
            && typeof(IDynamicRouting).IsAssignableFrom(type);
    }
}
