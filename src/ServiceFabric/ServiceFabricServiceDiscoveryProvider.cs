using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Ocelot.ServiceDiscovery;
using Ocelot.Values;

namespace Ocelot.ServiceFabric;

public class ServiceFabricServiceDiscoveryProvider : IServiceDiscoveryProvider
{
    public const string Type = "ServiceFabric";

    public string Name => Type;

    private readonly ServiceFabricConfiguration _configuration;

    public ServiceFabricServiceDiscoveryProvider(ServiceFabricConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<IEnumerable<Service>> GetAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IEnumerable<Service>>(new List<Service>
        {
            new(_configuration.ServiceName,
                new ServiceHostAndPort(_configuration.HostName, _configuration.Port),
                "doesnt matter with service fabric",
                "doesnt matter with service fabric",
                new List<string>()),
        });
    }
}
