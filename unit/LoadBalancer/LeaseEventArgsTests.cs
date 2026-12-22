using Ocelot.LoadBalancer;
using Ocelot.Values;

namespace Ocelot.UnitTests.LoadBalancer;

public class LeaseEventArgsTests
{
    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Ctor()
    {
        // Arrange
        ServiceHostAndPort host = new("host", 123);
        Lease lease = new(host, 3);
        Service service = new("s", new("h", 123), "", "", []);

        // Act
        LeaseEventArgs args = new(lease, service, 3);

        // Assert
        Assert.Equal(lease, args.Lease);
        Assert.Equal(service, args.Service);
        Assert.Equal(3, args.ServiceIndex);
    }
}
