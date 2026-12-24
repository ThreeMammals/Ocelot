using Ocelot.Values;

namespace Ocelot.ServiceDiscovery;

/// <summary>Provides downstream services for service discovery routes.</summary>
public interface IServiceDiscoveryProvider
{
    /// <summary>Gets the provider type name used to match <c>GlobalConfiguration.ServiceDiscoveryProvider.Type</c>.</summary>
    string Name { get; }

    /// <summary>Gets downstream services for the provider.</summary>
    /// <param name="cancellationToken">The token used to cancel discovery lookup.</param>
    /// <returns>The discovered downstream services.</returns>
    Task<IEnumerable<Service>> GetAsync(CancellationToken cancellationToken = default);
}
