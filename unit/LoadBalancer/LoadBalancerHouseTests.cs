using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Ocelot.Values;
using System.Reflection;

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
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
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
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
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
        var first = _house.Get(route, _serviceProviderConfig);
        var second = _house.Get(route, _serviceProviderConfig);

        // Assert
        Assert.Equal(loadBalancer, first.Data);
        Assert.Same(first.Data, second.Data);
        _factory.Verify(x => x.Get(route, _serviceProviderConfig), Times.Once);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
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
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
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
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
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
    [Trait("PR", "2324")]
    [Trait("Feat", "2319")]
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
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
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

    [Fact]
    [Trait("PR", "2465")]
    public async Task Get_ConcurrentRequests_ShouldCreateLoadBalancerOnce()
    {
        // Arrange
        const int Requests = 100;
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factoryEntered = new ManualResetEventSlim();
        using var releaseFactory = new ManualResetEventSlim();
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("test")
            .Build();
        var loadBalancer = new FakeLoadBalancer();
        _factory
            .Setup(x => x.Get(route, _serviceProviderConfig))
            .Returns(() =>
            {
                factoryEntered.Set();
                releaseFactory.Wait(cancellationToken);
                return new OkResponse<ILoadBalancer>(loadBalancer);
            });

        // Act
        var requests = Enumerable.Range(0, Requests)
            .Select(_ => Task.Run(() => _house.Get(route, _serviceProviderConfig)))
            .ToArray();
        factoryEntered.Wait(cancellationToken);
        releaseFactory.Set();
        var responses = await Task.WhenAll(requests);

        // Assert
        Assert.All(responses, response => Assert.Same(loadBalancer, response.Data));
        _factory.Verify(x => x.Get(route, _serviceProviderConfig), Times.Once);
    }

    [Fact]
    [Trait("PR", "2465")]
    public void Get_ServiceProviderConfigurationChanged_ShouldReplaceLoadBalancer()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("test")
            .Build();
        var updatedConfig = new ServiceProviderConfiguration
        {
            Type = "updatedType",
            Scheme = "myScheme",
            Host = "myHost",
            Port = 123,
            ConfigurationKey = "configKey",
        };
        var original = new FakeLoadBalancer();
        var replacement = new FakeLoadBalancer();
        _factory
            .Setup(x => x.Get(route, _serviceProviderConfig))
            .Returns(new OkResponse<ILoadBalancer>(original));
        _factory
            .Setup(x => x.Get(route, updatedConfig))
            .Returns(new OkResponse<ILoadBalancer>(replacement));

        // Act
        var first = _house.Get(route, _serviceProviderConfig);
        var second = _house.Get(route, updatedConfig);

        // Assert
        Assert.Same(original, first.Data);
        Assert.Same(replacement, second.Data);
        _factory.Verify(x => x.Get(route, _serviceProviderConfig), Times.Once);
        _factory.Verify(x => x.Get(route, updatedConfig), Times.Once);
    }

    [Fact]
    [Trait("PR", "2465")]
    public void Get_FactoryError_ShouldRetryWithNewEntry()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("test")
            .Build();
        var loadBalancer = new FakeLoadBalancer();
        _factory
            .SetupSequence(x => x.Get(route, _serviceProviderConfig))
            .Returns(new ErrorResponse<ILoadBalancer>(new CouldNotFindLoadBalancerCreatorError("first")))
            .Returns(new OkResponse<ILoadBalancer>(loadBalancer));

        // Act
        var first = _house.Get(route, _serviceProviderConfig);
        var second = _house.Get(route, _serviceProviderConfig);

        // Assert
        Assert.True(first.IsError);
        Assert.False(second.IsError);
        Assert.Same(loadBalancer, second.Data);
        _factory.Verify(x => x.Get(route, _serviceProviderConfig), Times.Exactly(2));
    }

    [Fact]
    [Trait("PR", "2465")]
    public async Task Get_FailedEntry_ShouldNotRemoveConcurrentReplacement()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var oldFactoryEntered = new ManualResetEventSlim();
        using var releaseOldFactory = new ManualResetEventSlim();
        var oldRoute = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("test")
            .Build();
        var newRoute = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("test")
            .Build();
        var replacement = new FakeLoadBalancer();
        _factory
            .Setup(x => x.Get(oldRoute, _serviceProviderConfig))
            .Returns(() =>
            {
                oldFactoryEntered.Set();
                releaseOldFactory.Wait(cancellationToken);
                return new ErrorResponse<ILoadBalancer>(new CouldNotFindLoadBalancerCreatorError("old"));
            });
        _factory
            .Setup(x => x.Get(newRoute, _serviceProviderConfig))
            .Returns(new OkResponse<ILoadBalancer>(replacement));

        // Act
        var oldRequest = Task.Run(() => _house.Get(oldRoute, _serviceProviderConfig));
        oldFactoryEntered.Wait(cancellationToken);
        var replaced = _house.Get(newRoute, _serviceProviderConfig);
        releaseOldFactory.Set();
        var failed = await oldRequest;
        var cachedReplacement = _house.Get(newRoute, _serviceProviderConfig);

        // Assert
        Assert.True(failed.IsError);
        Assert.Same(replacement, replaced.Data);
        Assert.Same(replacement, cachedReplacement.Data);
        _factory.Verify(x => x.Get(oldRoute, _serviceProviderConfig), Times.Once);
        _factory.Verify(x => x.Get(newRoute, _serviceProviderConfig), Times.Once);
    }

    [Fact]
    [Trait("PR", "2465")]
    public void Get_FactoryThrows_ShouldRemoveLazyEntryAndReturnUnableToFindError()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("throwing-test")
            .Build();
        _factory
            .Setup(x => x.Get(route, _serviceProviderConfig))
            .Throws(new InvalidOperationException("factory failure"));

        // Act
        var first = _house.Get(route, _serviceProviderConfig);
        var second = _house.Get(route, _serviceProviderConfig);

        // Assert
        Assert.All([first, second], result =>
        {
            Assert.True(result.IsError);
            Assert.IsType<UnableToFindLoadBalancerError>(result.Errors.Single());
        });
        _factory.Verify(x => x.Get(route, _serviceProviderConfig), Times.Exactly(2));
    }

    [Fact]
    [Trait("PR", "2465")]
    public void LoadBalancerEntry_EqualsAndGetHashCode_ShouldBeSupported()
    {
        // Arrange
        var entryType = typeof(LoadBalancerHouse).GetNestedType("LoadBalancerEntry", BindingFlags.NonPublic);
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerKey("entry-test")
            .Build();
        var otherRoute = new DownstreamRouteBuilder()
            .WithLoadBalancerKey("other-entry-test")
            .Build();
        var otherConfig = new ServiceProviderConfiguration
        {
            Type = "otherType",
            Scheme = "otherScheme",
            Host = "otherHost",
            Port = 456,
        };
        Func<Response<ILoadBalancer>> factory = () => new OkResponse<ILoadBalancer>(new FakeLoadBalancer());
        var first = Activator.CreateInstance(entryType, route, _serviceProviderConfig, factory);
        var second = Activator.CreateInstance(entryType, route, _serviceProviderConfig, factory);
        var otherRouteEntry = Activator.CreateInstance(entryType, otherRoute, _serviceProviderConfig, factory);
        var otherConfigEntry = Activator.CreateInstance(entryType, route, otherConfig, factory);
        var equals = entryType.GetMethod("Equals", [typeof(object)]);
        var hashCode = entryType.GetMethod("GetHashCode", Type.EmptyTypes);

        // Act
        bool firstEqualsItself = (bool)equals.Invoke(first, [first]);
        bool firstEqualsSecond = (bool)equals.Invoke(first, [second]);
        bool firstEqualsWrongObject = (bool)equals.Invoke(first, [new object()]);
        bool firstEqualsOtherRoute = (bool)equals.Invoke(first, [otherRouteEntry]);
        bool firstEqualsOtherConfig = (bool)equals.Invoke(first, [otherConfigEntry]);
        int firstHash = (int)hashCode.Invoke(first, null);
        int secondHash = (int)hashCode.Invoke(second, null);

        // Assert
        Assert.True(firstEqualsItself);
        Assert.False(firstEqualsSecond);
        Assert.False(firstEqualsWrongObject);
        Assert.False(firstEqualsOtherRoute);
        Assert.False(firstEqualsOtherConfig);
        Assert.NotEqual(0, firstHash);
        Assert.NotEqual(0, secondHash);
    }

    [Fact]
    [Trait("PR", "2465")]
    public async Task Get_CompetingReplacements_ShouldRetryAndReturnAReplacement()
    {
        // Arrange
        const int Attempts = 10_000;
        var originalRoute = new DownstreamRouteBuilder()
            .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), string.Empty, 0))
            .WithLoadBalancerKey("race-test")
            .Build();
        var replacementRoutes = Enumerable.Range(0, 2)
            .Select(i =>
            {
                var route = new DownstreamRouteBuilder()
                    .WithLoadBalancerOptions(new LoadBalancerOptions(nameof(FakeLoadBalancer), i.ToString(), 0))
                    .WithLoadBalancerKey("race-test")
                    .Build();
                var replacement = new FakeLoadBalancer();
                _factory
                    .Setup(x => x.Get(route, _serviceProviderConfig))
                    .Returns(new OkResponse<ILoadBalancer>(replacement));
                return route;
            })
            .ToArray();

        // Seed a matching entry first.
        _factory
            .Setup(x => x.Get(originalRoute, _serviceProviderConfig))
            .Returns(new OkResponse<ILoadBalancer>(new FakeLoadBalancer()));
        _ = _house.Get(originalRoute, _serviceProviderConfig);

        // Act
        var responses = await Task.WhenAll(
            Enumerable.Range(0, Attempts)
                .Select(i => Task.Run(() =>
                    _house.Get(replacementRoutes[i % replacementRoutes.Length], _serviceProviderConfig))));

        // Assert
        Assert.All(responses, response => Assert.False(response.IsError));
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
