using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ocelot.Configuration;
using Ocelot.DependencyInjection;
using Ocelot.DownstreamUrlCreator;
using Ocelot.ServiceDiscovery;

namespace Ocelot.ServiceFabric;

public static class ServiceFabricServiceCollectionExtensions
{
    public static IOcelotBuilder AddServiceFabric(this IOcelotBuilder builder)
    {
        builder.Services
            .AddSingleton<ServiceDiscoveryFinderDelegate>(CreateServiceFabricServiceDiscoveryProvider)
            .Replace(ServiceDescriptor.Singleton<IDownstreamPathFormatter, ServiceFabricDownstreamPathFormatter>());
        return builder;
    }

    private static IServiceDiscoveryProvider CreateServiceFabricServiceDiscoveryProvider(
        IServiceProvider provider, ServiceProviderConfiguration config, DownstreamRoute route)
    {
        if (!ServiceFabricServiceDiscoveryProvider.Type.Equals(config.Type, StringComparison.OrdinalIgnoreCase))
            return null;

        var configuration = new ServiceFabricConfiguration(config.Host, config.Port, route.ServiceName);
        return new ServiceFabricServiceDiscoveryProvider(configuration);
    }
}
