using Ocelot.Configuration.File;

namespace Ocelot.Configuration.Creator;

public interface IRouteKeyCreator
{
    string Create(FileRoute route, LoadBalancerOptions loadBalancing);
    string Create(FileDynamicRoute route, LoadBalancerOptions loadBalancing);
    string Create(string serviceNamespace, string serviceName, LoadBalancerOptions loadBalancing);

    /// <summary>
    /// Creates the key of the route based on its downstream addresses, in which host aliases are already resolved.
    /// </summary>
    /// <remarks>By default, the <paramref name="downstreamAddresses"/> are ignored and the key is created by the <see cref="Create(FileRoute, LoadBalancerOptions)"/> method.</remarks>
    /// <param name="route">The route object.</param>
    /// <param name="loadBalancing">Final options for load balancing.</param>
    /// <param name="downstreamAddresses">The downstream addresses of the route.</param>
    /// <returns>A <see langword="string"/> object containing the key.</returns>
    string Create(FileRoute route, LoadBalancerOptions loadBalancing, List<DownstreamHostAndPort> downstreamAddresses) => Create(route, loadBalancing);
}
