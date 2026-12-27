using Ocelot.Configuration.File;

namespace Ocelot.Configuration.Creator;

public interface IRouteKeyCreator
{
    string Create(FileRoute route, LoadBalancerOptions loadBalancing);

    /// <summary>
    /// Creates the key of the route based on the given downstream <paramref name="addresses"/>, in which host aliases are already resolved.
    /// </summary>
    /// <remarks>By default, the <paramref name="addresses"/> are ignored and the key is created by the <see cref="Create(FileRoute, LoadBalancerOptions)"/> method.</remarks>
    /// <param name="route">The route object.</param>
    /// <param name="loadBalancing">Final options for load balancing.</param>
    /// <param name="addresses">The downstream addresses of the route.</param>
    /// <returns>A <see langword="string"/> object containing the key.</returns>
    string Create(FileRoute route, LoadBalancerOptions loadBalancing, IEnumerable<DownstreamHostAndPort> addresses) => Create(route, loadBalancing);

    string Create(FileDynamicRoute route, LoadBalancerOptions loadBalancing);
    string Create(string serviceNamespace, string serviceName, LoadBalancerOptions loadBalancing);
}
