using Ocelot.Configuration;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Ocelot.ServiceDiscovery;

namespace Ocelot.LoadBalancer.Creators;

public class RoundRobinCreator : ILoadBalancerCreator
{
    public Response<ILoadBalancer> Create(DownstreamRoute route, IServiceDiscoveryProvider serviceProvider)
    {
        var loadBalancer = new RoundRobin(
            serviceProvider.GetAsync,
            !string.IsNullOrEmpty(route.ServiceName)
                ? route.ServiceName
                : route.LoadBalancerKey)
        {
            ConnectionRefusedCooldownInMs = route.LoadBalancerOptions?.ConnectionRefusedCooldownInMs ?? 0,
        };
        return new OkResponse<ILoadBalancer>(loadBalancer);
    }

    public string Type => nameof(RoundRobin);
}
