using Ocelot.Configuration;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using System.Collections.Concurrent;

namespace Ocelot.LoadBalancer;

public class LoadBalancerHouse : ILoadBalancerHouse
{
    private readonly ILoadBalancerFactory _factory;
    private readonly ConcurrentDictionary<string, LoadBalancerEntry> _loadBalancers;

    public LoadBalancerHouse(ILoadBalancerFactory factory)
    {
        _factory = factory;
        _loadBalancers = new();
    }

    public Response<ILoadBalancer> Get(DownstreamRoute route, ServiceProviderConfiguration config)
    {
        try
        {
            var key = route.LoadBalancerKey;
            while (true)
            {
                var candidate = new LoadBalancerEntry(route, config, () => _factory.Get(route, config));
                var current = _loadBalancers.GetOrAdd(key, candidate);
                if (!current.Matches(route, config))
                {
                    if (_loadBalancers.TryUpdate(key, candidate, current))
                    {
                        current = candidate;
                    }
                    else
                    {
                        continue;
                    }
                }

                Response<ILoadBalancer> result;
                try
                {
                    result = current.Response.Value;
                }
                catch
                {
                    _loadBalancers.TryRemove(new(key, current));
                    throw;
                }

                if (result.IsError)
                {
                    _loadBalancers.TryRemove(new(key, current));
                }

                return result;
            }
        }
        catch (Exception ex)
        {
            return new ErrorResponse<ILoadBalancer>(
                new UnableToFindLoadBalancerError($"Unable to find load balancer for '{route.LoadBalancerKey}'. Exception: {ex};"));
        }
    }

    private readonly struct LoadBalancerEntry : IEquatable<LoadBalancerEntry>
    {
        public LoadBalancerEntry(DownstreamRoute route, ServiceProviderConfiguration config, Func<Response<ILoadBalancer>> factory)
        {
            _route = route;
            _config = config;
            Response = new(factory, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        private readonly DownstreamRoute _route;
        private readonly ServiceProviderConfiguration _config;
        public Lazy<Response<ILoadBalancer>> Response { get; }

        public bool Matches(DownstreamRoute route, ServiceProviderConfiguration config)
            => ReferenceEquals(_route, route) && ReferenceEquals(_config, config);

        public bool Equals(LoadBalancerEntry other)
            => ReferenceEquals(_route, other._route)
                && ReferenceEquals(_config, other._config)
                && ReferenceEquals(Response, other.Response);

        public override bool Equals(object obj)
            => obj is LoadBalancerEntry other && Equals(other);

        public override int GetHashCode()
            => HashCode.Combine(_route, _config, Response);
    }
}
