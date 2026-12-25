using Ocelot.Configuration;

namespace Ocelot.ServiceDiscovery;

/// <summary>Creates a matching service discovery provider from the configured provider type and route.</summary>
/// <param name="provider">The application service provider.</param>
/// <param name="config">The effective service discovery configuration.</param>
/// <param name="route">The downstream route being resolved.</param>
/// <returns>A matching provider, or <see langword="null"/> when this finder does not support the provider type.</returns>
public delegate IServiceDiscoveryProvider ServiceDiscoveryFinderDelegate(IServiceProvider provider, ServiceProviderConfiguration config, DownstreamRoute route);
