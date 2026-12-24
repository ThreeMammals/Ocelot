using Ocelot.Configuration;
using Ocelot.Responses;
namespace Ocelot.ServiceDiscovery;

/// <summary>Creates a service discovery provider for a route and provider configuration.</summary>
public interface IServiceDiscoveryProviderFactory
{
    /// <summary>Gets the provider to use for the route.</summary>
    /// <param name="serviceConfig">Configured service discovery provider options.</param>
    /// <param name="route">The downstream route that uses service discovery.</param>
    /// <returns>A provider response or a discovery error.</returns>
    Response<IServiceDiscoveryProvider> Get(ServiceProviderConfiguration serviceConfig, DownstreamRoute route);
}
