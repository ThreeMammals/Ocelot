using Ocelot.Configuration;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Ocelot.ServiceDiscovery.Providers;

namespace Ocelot.LoadBalancer.Creators;

public class CookieStickySessionsCreator : ILoadBalancerCreator
{
    private readonly ILoadBalancerStickySessionStorage _sessionStorage;

    public CookieStickySessionsCreator(ILoadBalancerStickySessionStorage sessionStorage)
        => _sessionStorage = sessionStorage;

    public Response<ILoadBalancer> Create(DownstreamRoute route, IServiceDiscoveryProvider serviceProvider)
    {
        var options = route.LoadBalancerOptions;
        var loadBalancer = new RoundRobin(serviceProvider.GetAsync, route.LoadBalancerKey);
        return new OkResponse<ILoadBalancer>(
            new CookieStickySessions(loadBalancer, options, _sessionStorage));
    }

    public string Type => nameof(CookieStickySessions);
}
