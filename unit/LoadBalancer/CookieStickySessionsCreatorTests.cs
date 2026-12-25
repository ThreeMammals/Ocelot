using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Infrastructure;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Creators;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Middleware;
using Ocelot.ServiceDiscovery;
using Ocelot.Values;

namespace Ocelot.UnitTests.LoadBalancer;

public class CookieStickySessionsCreatorTests : UnitTest
{
    private readonly CookieStickySessionsCreator _creator;
    private readonly Mock<IServiceDiscoveryProvider> _serviceProvider;
    private readonly Mock<ILoadBalancerStickySessionStorage> _sessionStorage;

    public CookieStickySessionsCreatorTests()
    {
        _sessionStorage = new();
        _creator = new(_sessionStorage.Object);
        _serviceProvider = new();
    }

    [Fact]
    [Trait("PR", "1155")]
    [Trait("Feat", "961")]
    public void Should_return_instance_of_expected_load_balancer_type()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions("myType", "myKey", 1000))
            .Build();

        // Act
        var loadBalancer = _creator.Create(route, _serviceProvider.Object);

        // Assert
        Assert.IsType<CookieStickySessions>(loadBalancer.Data);
    }

    [Fact]
    [Trait("PR", "1155")]
    [Trait("Feat", "961")]
    public void Should_return_expected_name()
    {
        // Arrange, Act, Assert
        Assert.Equal(nameof(CookieStickySessions), _creator.Type);
    }

    [Fact]
    [Trait("PR", "1405")] // https://github.com/ThreeMammals/Ocelot/pull/1405
    [Trait("Feat", "1408")] // https://github.com/ThreeMammals/Ocelot/issues/1408
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_pass_session_storage_to_created_load_balancer()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerKey("route")
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(CookieStickySessions), "sessionid", 1000))
            .Build();
        var context = new DefaultHttpContext();
        context.Items.UpsertDownstreamRoute(route);
        _serviceProvider.Setup(x => x.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<Service>
        {
            new("service", new ServiceHostAndPort("host", 80), string.Empty, string.Empty, Array.Empty<string>()),
        });
        _sessionStorage.Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((StickySession)null);

        var loadBalancer = _creator.Create(route, _serviceProvider.Object).Data;

        // Act
        await loadBalancer.LeaseAsync(context);

        // Assert
        _sessionStorage.Verify(
            x => x.SetAsync(It.IsAny<string>(), It.IsAny<StickySession>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
