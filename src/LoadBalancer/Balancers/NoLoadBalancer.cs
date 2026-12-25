using Microsoft.AspNetCore.Http;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Ocelot.Values;

namespace Ocelot.LoadBalancer.Balancers;

public class NoLoadBalancer : ILoadBalancer
{
    private readonly Func<CancellationToken, Task<IEnumerable<Service>>> _services;

    public NoLoadBalancer(Func<CancellationToken, Task<IEnumerable<Service>>> services)
    {
        _services = services;
    }

    public string Type => nameof(NoLoadBalancer);

    public async Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext httpContext)
    {
        var collection = await _services.Invoke(httpContext.RequestAborted);
        var services = collection?.ToList() ?? [];
        if (services.Count == 0)
        {
            return new ErrorResponse<ServiceHostAndPort>(new ServicesAreEmptyError($"There were no services in {Type}!"));
        }

        var service = await Task.FromResult(services.FirstOrDefault());
        return new OkResponse<ServiceHostAndPort>(service.HostAndPort);
    }

    public void Release(ServiceHostAndPort hostAndPort)
    {
    }
}
