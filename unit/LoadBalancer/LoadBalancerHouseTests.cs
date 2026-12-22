using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Ocelot.Values;

namespace Ocelot.UnitTests.LoadBalancer;

public class LoadBalancerHouseTests : UnitTest
{
    private readonly LoadBalancerHouse _house;
    private readonly Mock<ILoadBalancerFactory> _factory;
    private readonly ServiceProviderConfiguration _serviceProviderConfig;

    public LoadBalancerHouseTests()
    {
        _factory = new Mock<ILoadBalancerFactory>();
        _house = new LoadBalancerHouse(_factory.Object);
        _serviceProviderConfig = new()
        {
            Type = "myType",
            Scheme = "myScheme",
            Host = "myHost",
            Port = 123,
            ConfigurationKey = "configKey",
        };
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_store_load_balancer_on_first_request()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerKey("test")
            .Build();
        var loadBalancer = new FakeLoadBalancer();
        _factory.Setup(x => x.Get(route, _serviceProviderConfig)).Returns(new OkResponse<ILoadBalancer>(loadBalancer));

        // Act
        var result = _house.Get(route, _serviceProviderConfig);

        // Assert
        Assert.Equal(false, result.IsError);
        Assert.IsType<OkResponse<ILoadBalancer>>(result);
        Assert.Equal(loadBalancer, result.Data);
        _factory.Verify(x => x.Get(route, _serviceProviderConfig), Times.Once);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_not_store_load_balancer_on_second_request()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("test")
            .Build();
        var loadBalancer = new FakeLoadBalancer();
        _factory.Setup(x => x.Get(route, _serviceProviderConfig)).Returns(new OkResponse<ILoadBalancer>(loadBalancer));

        // Act
        var result = _house.Get(route, _serviceProviderConfig);

        // Assert
        Assert.Equal(loadBalancer, result.Data);
        _factory.Verify(x => x.Get(route, _serviceProviderConfig), Times.Once);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_store_load_balancers_by_key()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("test")
            .Build();
        var route2 = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeRoundRobinLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("testtwo")
            .Build();
        var loadBalancer = new FakeLoadBalancer();
        var loadBalancer2 = new FakeRoundRobinLoadBalancer();
        _factory.Setup(x => x.Get(route, _serviceProviderConfig)).Returns(new OkResponse<ILoadBalancer>(loadBalancer));
        _factory.Setup(x => x.Get(route2, _serviceProviderConfig)).Returns(new OkResponse<ILoadBalancer>(loadBalancer2));

        // Act
        var result = _house.Get(route, _serviceProviderConfig);
        Assert.IsType<FakeLoadBalancer>(result.Data);

        // Act
        result = _house.Get(route2, _serviceProviderConfig);
        Assert.IsType<FakeRoundRobinLoadBalancer>(result.Data);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_return_error_if_exception()
    {
        // Arrange
        var route = new DownstreamRouteBuilder().Build();

        // Act
        var result = _house.Get(route, _serviceProviderConfig);

        // Assert
        Assert.True(result.IsError);
        Assert.IsType<UnableToFindLoadBalancerError>(result.Errors[0]);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_get_new_load_balancer_if_route_load_balancer_has_changed()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("test")
            .Build();
        var route2 = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(LeastConnection), string.Empty, 0))
            .WithLoadBalancerKey("test")
            .Build();
        var loadBalancer = new FakeLoadBalancer();
        _factory.Setup(x => x.Get(route, _serviceProviderConfig)).Returns(new OkResponse<ILoadBalancer>(loadBalancer));

        // Act
        var result = _house.Get(route, _serviceProviderConfig);
        Assert.IsType<FakeLoadBalancer>(result.Data);
        _factory.Setup(x => x.Get(route2, _serviceProviderConfig)).Returns(new OkResponse<ILoadBalancer>(new LeastConnection(null, null)));

        // Act
        result = _house.Get(route2, _serviceProviderConfig);
        Assert.IsType<LeastConnection>(result.Data);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void GetResponse_IsError()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerKey("test")
            .Build();
        var loadBalancer = new FakeLoadBalancer();
        _factory.Setup(x => x.Get(route, _serviceProviderConfig))
            .Returns(new ErrorResponse<ILoadBalancer>(new CouldNotFindLoadBalancerCreatorError($"Could not find load balancer creator for Type: FakeLoadBalancer, please check your config specified the correct load balancer and that you have registered a class with the same name.")));

        // Act
        var result = _house.Get(route, _serviceProviderConfig);

        // Assert
        Assert.True(result.IsError);
        Assert.IsType<ErrorResponse<ILoadBalancer>>(result);
        Assert.Null(result.Data);
        _factory.Verify(x => x.Get(route, _serviceProviderConfig), Times.Once);
        Assert.IsType<CouldNotFindLoadBalancerCreatorError>(result.Errors.Single());
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void TypesMismatched_ShouldReturnError()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerKey("test")
            .Build();
        var loadBalancer = new FakeLoadBalancer();
        _factory.Setup(x => x.Get(route, _serviceProviderConfig)).Returns(new OkResponse<ILoadBalancer>(loadBalancer));

        // Other route has the same LoadBalancerKey but types are different
        var route2 = new DownstreamRouteBuilder()
            .WithLoadBalancerKey(route.LoadBalancerKey)
            .WithLoadBalancerOptions(new() { Type = "bla-bla" })
            .Build();
        _factory.Setup(x => x.Get(route2, _serviceProviderConfig))
            .Returns(new ErrorResponse<ILoadBalancer>(new CouldNotFindLoadBalancerCreatorError($"Could not find load balancer creator for Type: {route2.LoadBalancerOptions.Type}, please check your config specified the correct load balancer and that you have registered a class with the same name.")));

        // Act
        var result = _house.Get(route2, _serviceProviderConfig);

        // Assert
        Assert.True(result.IsError);
        Assert.IsType<ErrorResponse<ILoadBalancer>>(result);
        Assert.Null(result.Data);
        _factory.Verify(x => x.Get(route2, _serviceProviderConfig), Times.Once);
        var error = Assert.IsType<CouldNotFindLoadBalancerCreatorError>(result.Errors.Single());
        Assert.Equal("Could not find load balancer creator for Type: bla-bla, please check your config specified the correct load balancer and that you have registered a class with the same name.", error.Message);
    }

    private class FakeLoadBalancer : ILoadBalancer
    {
        public string Type => nameof(FakeLoadBalancer);
        public Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext httpContext) => throw new NotImplementedException();
        public void Release(ServiceHostAndPort hostAndPort) => throw new NotImplementedException();
    }

    private class FakeRoundRobinLoadBalancer : ILoadBalancer
    {
        public string Type => nameof(FakeRoundRobinLoadBalancer);
        public Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext httpContext) => throw new NotImplementedException();
        public void Release(ServiceHostAndPort hostAndPort) => throw new NotImplementedException();
    }
}
