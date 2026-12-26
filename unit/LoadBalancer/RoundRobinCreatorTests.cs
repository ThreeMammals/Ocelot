using Ocelot.Configuration.Builder;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Creators;
using Ocelot.ServiceDiscovery;
using System.Reflection;

namespace Ocelot.UnitTests.LoadBalancer;

public class RoundRobinCreatorTests : UnitTest
{
    private readonly RoundRobinCreator _creator;
    private readonly Mock<IServiceDiscoveryProvider> _serviceProvider;

    public RoundRobinCreatorTests()
    {
        _creator = new RoundRobinCreator();
        _serviceProvider = new Mock<IServiceDiscoveryProvider>();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("PR", "1155")]
    [Trait("Feat", "961")]
    public void Should_return_instance_of_expected_load_balancer_type(bool isNullServiceName)
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithServiceName(isNullServiceName ? null : "myService")
            .WithLoadBalancerKey("key")
            .Build();

        // Act
        var loadBalancer = _creator.Create(route, _serviceProvider.Object);

        // Assert
        Assert.IsType<RoundRobin>(loadBalancer.Data);
        var balancer = loadBalancer.Data as RoundRobin;
        var field = balancer.GetType().GetField("_serviceName", BindingFlags.Instance | BindingFlags.NonPublic);
        var serviceName = field.GetValue(balancer) as string;
        Assert.Equal(isNullServiceName ? "key" : "myService", serviceName);
    }

    [Fact]
    [Trait("Bug", "1041")]
    public void Should_pass_connection_refused_cooldown_to_round_robin()
    {
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new() { ConnectionRefusedCooldownInMs = 30000 })
            .Build();

        var result = _creator.Create(route, _serviceProvider.Object);

        Assert.Equal(30000, Assert.IsType<RoundRobin>(result.Data).ConnectionRefusedCooldownInMs);
    }

    [Fact]
    [Trait("PR", "1155")]
    [Trait("Feat", "961")]
    public void Should_return_expected_name()
    {
        // Arrange, Act, Assert
        Assert.Equal(nameof(RoundRobin), _creator.Type);
    }
}
