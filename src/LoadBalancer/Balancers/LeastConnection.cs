using Microsoft.AspNetCore.Http;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Ocelot.Values;
using System.Collections.Concurrent;

namespace Ocelot.LoadBalancer.Balancers;

public class LeastConnection : ILoadBalancer
{
    private readonly Func<CancellationToken, Task<IEnumerable<Service>>> _services;
    private readonly ConcurrentDictionary<ServiceHostAndPort, int> _leases;
    private readonly string _serviceName;
    private readonly Lock SyncRoot = new();

    public string Type => nameof(LeastConnection);

    public LeastConnection(Func<CancellationToken, Task<IEnumerable<Service>>> services, string serviceName)
    {
        _services = services;
        _serviceName = serviceName;
        _leases = new();
    }

    public event EventHandler<LeaseEventArgs> Leased;
    protected virtual void OnLeased(LeaseEventArgs e) => Leased?.Invoke(this, e);

    public async Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext httpContext)
    {
        var collection = await _services.Invoke(httpContext.RequestAborted);
        var services = collection?.ToList() ?? [];
        if (services.Count == 0)
        {
            return new ErrorResponse<ServiceHostAndPort>(new ServicesAreNullError($"Services were null/empty in {Type} for '{_serviceName}' during {nameof(LeaseAsync)} operation!"));
        }

        Lease wanted;
        Service selectedService;
        int index;
        lock (SyncRoot)
        {
            //todo - maybe this should be moved somewhere else...? Maybe on a repeater on seperate thread? loop every second and update or something?
            UpdateLeasing(services);

            wanted = GetLeaseWithLeastConnections(services);

            index = services.FindIndex(s => s.HostAndPort == wanted);
            selectedService = services[index];
        }

        OnLeased(new(wanted, selectedService, index));
        return new OkResponse<ServiceHostAndPort>(new(wanted.HostAndPort));
    }

    public void Release(ServiceHostAndPort hostAndPort)
    {
        while (_leases.TryGetValue(hostAndPort, out var connections))
        {
            if (connections == 0 || _leases.TryUpdate(hostAndPort, connections - 1, connections))
                break;
        }
    }

    private Lease GetLeaseWithLeastConnections(List<Service> services)
    {
        var min = services.Min(service => _leases[service.HostAndPort]);
        var selected = services.First(service => _leases[service.HostAndPort] == min);
        var connections = _leases.AddOrUpdate(
            selected.HostAndPort,
            1,
            (_, current) => current + 1);
        return new(selected.HostAndPort, connections);
    }

    private void UpdateLeasing(List<Service> services)
    {
        var currentHosts = services.Select(service => service.HostAndPort).ToHashSet();
        foreach (var hostAndPort in _leases.Keys)
        {
            if (!currentHosts.Contains(hostAndPort))
                _ = _leases.TryRemove(hostAndPort, out _);
        }

        foreach (var service in services)
        {
            _ = _leases.TryAdd(service.HostAndPort, 0);
        }
    }
}
