using Ocelot.ServiceDiscovery;
using Ocelot.Values;

namespace Ocelot.ServiceFabric;

public class ServiceFabricServiceDiscoveryProvider : IServiceDiscoveryProvider
{
    public const string Type = "ServiceFabric";

    public string Name => Type;

    private readonly ServiceFabricConfiguration _configuration;

    public ServiceFabricServiceDiscoveryProvider(ServiceFabricConfiguration configuration)
        => _configuration = configuration;

    public Task<IEnumerable<Service>> GetAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IEnumerable<Service>>(
        [
            new(_configuration.ServiceName,
                new ServiceHostAndPort(_configuration.HostName, _configuration.Port),
                id: "doesnt matter with service fabric",
                version: "doesnt matter with service fabric",
                tags: []),
        ]);
    }
}
