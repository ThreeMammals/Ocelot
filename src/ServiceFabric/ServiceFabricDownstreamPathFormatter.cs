using Ocelot.Configuration;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.DownstreamUrlCreator;
using Ocelot.Request.Middleware;
using Ocelot.Values;

namespace Ocelot.ServiceFabric;

public sealed class ServiceFabricDownstreamPathFormatter : DefaultDownstreamPathFormatter
{
    public override void Format(DownstreamRequest request, DownstreamRoute route,
        IInternalConfiguration configuration, IReadOnlyList<PlaceholderNameAndValue> placeholders, DownstreamPath path)
    {
        base.Format(request, route, configuration, placeholders, path);

        if (!route.UseServiceDiscovery ||
            !ServiceFabricServiceDiscoveryProvider.Type.Equals(configuration.ServiceProviderConfiguration.Type, StringComparison.OrdinalIgnoreCase))
            return;

        var serviceName = Replace(route.ServiceName, placeholders);
        request.AbsolutePath = $"/{serviceName.Value}{request.AbsolutePath}";
    }
}
