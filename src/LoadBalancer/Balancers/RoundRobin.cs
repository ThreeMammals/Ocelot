using Microsoft.AspNetCore.Http;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Ocelot.Values;
using System.Collections.Concurrent;

namespace Ocelot.LoadBalancer.Balancers;

public class RoundRobin : ILoadBalancer
{
    private readonly Func<CancellationToken, Task<IEnumerable<Service>>> _servicesDelegate;
    private readonly string _serviceName;
    private readonly ConcurrentDictionary<ServiceHostAndPort, int> _leasing;

    public string Type => nameof(RoundRobin);

    public RoundRobin(Func<CancellationToken, Task<IEnumerable<Service>>> services, string serviceName)
    {
        ArgumentNullException.ThrowIfNull(services);
        _servicesDelegate = services;
        _serviceName = serviceName;
        _leasing = new();
    }

    private readonly ConcurrentDictionary<string, int> LastIndices = new();
    private readonly Lock SyncRoot = new();

    public event EventHandler<LeaseEventArgs> Leased;
    protected virtual void OnLeased(LeaseEventArgs e) => Leased?.Invoke(this, e);

    public virtual async Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext httpContext)
    {
        var collection = await _servicesDelegate.Invoke(httpContext.RequestAborted);
        var services = collection?.ToList() ?? [];
        if (services.Count == 0)
        {
            return new ErrorResponse<ServiceHostAndPort>(new ServicesAreEmptyError($"There were no services in {Type} for '{_serviceName}' during {nameof(LeaseAsync)} operation!"));
        }

        Lease wanted;
        Service next;
        int index;
        lock (SyncRoot)
        {
            var readMe = CaptureState(services, out int count);
            if (!TryScanNext(readMe, out next, out index))
            {
                return new ErrorResponse<ServiceHostAndPort>(new ServicesAreNullError($"The service at index {index} was null in {Type} for {_serviceName} during the {nameof(LeaseAsync)} operation. Total services count: {count}."));
            }

            wanted = ProcessLeasing(readMe, next); // Happy path: Lease now
        }

        OnLeased(new(wanted, next, index));
        return new OkResponse<ServiceHostAndPort>(next.HostAndPort);
    }

    public virtual void Release(ServiceHostAndPort hostAndPort)
    {
        while (_leasing.TryGetValue(hostAndPort, out var connections))
        {
            if (connections == 0 || _leasing.TryUpdate(hostAndPort, connections - 1, connections))
                break;
        }
    }

    /// <summary>Capture the count value because another thread might modify the list.</summary>
    /// <param name="services">Mutable collection of services.</param>
    /// <param name="count">Captured count value.</param>
    /// <returns>Captured collection as a <see cref="Array"/> object.</returns>
    private static Service[] CaptureState(List<Service> services, out int count)
    {
        // Capture the count value because another thread might modify the list
        count = services.Count;
        var readMe = new Service[count];
        services.CopyTo(readMe);
        return readMe;
    }

    /// <summary>Scan for the next online service instance which must be healthy.</summary>
    /// <param name="readme">Read-only collection.</param>
    /// <param name="next">The next online service to return.</param>
    /// <param name="index">The index of the next service to return.</param>
    /// <returns><see langword="true"/> if found next online service; otherwise <see langword="false"/>.</returns>
    private bool TryScanNext(Service[] readme, out Service next, out int index)
    {
        int length = readme.Length, stop = length;
        LastIndices.TryGetValue(_serviceName, out int last);
        if (last >= length)
        {
            last = 0;
        }

        next = null;
        index = last;

        // Scan for the next service instance
        // TODO Check real health status
        while (next?.HostAndPort == null && stop-- > 0)
        {
            index = last;
            next = readme[last];
            LastIndices[_serviceName] = (++last < length) ? last : 0;
        }

        return next != null;
    }

    private Lease ProcessLeasing(Service[] readme, Service next)
    {
        UpdateLeasing(readme);
        return GetLease(next);
    }

    private Lease GetLease(Service @for)
    {
        var connections = _leasing.AddOrUpdate(
            @for.HostAndPort,
            1,
            (_, current) => current + 1);
        return new(@for.HostAndPort, connections);
    }

    private void UpdateLeasing(IList<Service> services)
    {
        // Don't remove leasing data of old services, so keep data during life time of the load balancer
        foreach (var service in services)
        {
            if (service != null)
                _ = _leasing.TryAdd(service.HostAndPort, 0);
        }
    }
}
