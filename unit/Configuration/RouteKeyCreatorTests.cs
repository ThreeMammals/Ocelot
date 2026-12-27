using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.LoadBalancer.Balancers;

namespace Ocelot.UnitTests.Configuration;

public class RouteKeyCreatorTests : UnitTest
{
    private readonly RouteKeyCreator _creator = new();

    [Fact]
    public void Should_return_sticky_session_key()
    {
        // Arrange
        FileRoute route = new();
        LoadBalancerOptions options = new(nameof(CookieStickySessions), "testy", null);

        // Act
        var result = _creator.Create(route, options);

        // Assert
        result.ShouldBe("CookieStickySessions:testy");
    }

    [Fact]
    public void Should_return_route_key()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/product",
            UpstreamHttpMethod = ["GET", "POST", "PUT"],
            DownstreamHostAndPorts = new()
            {
                new("localhost", 8080),
                new("localhost", 4430),
            },
        };
        LoadBalancerOptions options = new();

        // Act
        var result = _creator.Create(route, options);

        // Assert
        result.ShouldBe("GET,POST,PUT|/api/product|no-host|localhost:8080,localhost:4430|no-svc-ns|no-svc-name|NoLoadBalancer|no-lb-key");
    }

    [Fact]
    public void Should_return_route_key_with_upstream_host()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHost = "my-host",
            UpstreamPathTemplate = "/api/product",
            UpstreamHttpMethod = ["GET", "POST", "PUT"],
            DownstreamHostAndPorts = new()
            {
                new("localhost", 8080),
                new("localhost", 4430),
            },
        };
        LoadBalancerOptions options = new();

        // Act
        var result = _creator.Create(route, options);

        // Assert
        result.ShouldBe("GET,POST,PUT|/api/product|my-host|localhost:8080,localhost:4430|no-svc-ns|no-svc-name|NoLoadBalancer|no-lb-key");
    }

    [Fact]
    public void Should_return_route_key_with_svc_name()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/product",
            UpstreamHttpMethod = ["GET", "POST", "PUT"],
            ServiceName = "products-service",
        };
        LoadBalancerOptions options = new();

        // Act
        var result = _creator.Create(route, options);

        // Assert
        result.ShouldBe("GET,POST,PUT|/api/product|no-host|no-host-and-port|no-svc-ns|products-service|NoLoadBalancer|no-lb-key");
    }

    [Fact]
    public void Should_return_route_key_with_load_balancer_options()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/product",
            UpstreamHttpMethod = ["GET", "POST", "PUT"],
            ServiceName = "products-service",
            LoadBalancerOptions = new FileLoadBalancerOptions
            {
                Type = nameof(LeastConnection),
                Key = "testy",
            },
        };
        LoadBalancerOptions options = new(route.LoadBalancerOptions);

        // Act
        var result = _creator.Create(route, options);

        // Assert
        result.ShouldBe("GET,POST,PUT|/api/product|no-host|no-host-and-port|no-svc-ns|products-service|LeastConnection|testy");
    }

    [Fact]
    [Trait("Feat", "585")]
    [Trait("Feat", "2319")]
    public void Create_FileDynamicRoute_TryStickySession()
    {
        // Arrange
        FileDynamicRoute route = new();
        LoadBalancerOptions options = new(nameof(CookieStickySessions), "TestKey", null);

        // Act
        var actual = _creator.Create(route, options);

        // Assert
        Assert.Equal("CookieStickySessions:TestKey", actual);
    }

    [Fact]
    [Trait("Feat", "585")]
    [Trait("Feat", "2319")]
    public void Create_FileDynamicRoute_HasLoadBalancingKey()
    {
        // Arrange
        FileDynamicRoute route = new();
        LoadBalancerOptions options = new(nameof(RoundRobin), "LBKey", null);

        // Act
        var actual = _creator.Create(route, options);

        // Assert
        Assert.Equal("LBKey", actual);
    }

    [Fact]
    [Trait("Feat", "585")]
    [Trait("Feat", "2319")]
    public void Create_FileDynamicRoute_NoLBKey()
    {
        // Arrange
        FileDynamicRoute route = new()
        {
            ServiceName = "test",
            ServiceNamespace = "namespace",
        };
        LoadBalancerOptions options = new(nameof(RoundRobin), null, null);

        // Act
        var actual = _creator.Create(route, options);

        // Assert
        Assert.Equal("namespace.test", actual);
    }

    [Fact]
    [Trait("Feat", "585")]
    [Trait("Feat", "2319")]
    public void Create_String_String_TryStickySession()
    {
        // Arrange
        LoadBalancerOptions options = new(nameof(CookieStickySessions), "TestKey", null);

        // Act
        var actual = _creator.Create("namespace", "service", options);

        // Assert
        Assert.Equal("CookieStickySessions:TestKey", actual);
    }

    [Fact]
    [Trait("Feat", "585")]
    [Trait("Feat", "2319")]
    public void Create_String_String_HasLoadBalancingKey()
    {
        // Arrange
        LoadBalancerOptions options = new(nameof(RoundRobin), "LBKey", null);

        // Act
        var actual = _creator.Create("namespace", "service", options);

        // Assert
        Assert.Equal("LBKey", actual);
    }

    [Fact]
    [Trait("Feat", "585")]
    [Trait("Feat", "2319")]
    public void Create_String_String_NoLBKey()
    {
        // Arrange
        LoadBalancerOptions options = new(nameof(RoundRobin), null, null);

        // Act
        var actual = _creator.Create("namespace", "service", options);

        // Assert
        Assert.Equal("namespace.service", actual);
    }

    [Fact]
    [Trait("Feat", "585")]
    [Trait("Feat", "2319")]
    public void AsString()
    {
        // Arrange, Act, Assert
        FileHostAndPort host = null;
        var actual = RouteKeyCreator.AsString(host);
        Assert.Null(actual);

        // Arrange, Act, Assert
        host = new("test.host", 123);
        actual = RouteKeyCreator.AsString(host);
        Assert.Equal("test.host:123", actual);
    }

    #region Feat 692: Downstream host aliases

    [Fact]
    [Trait("Feat", "692")]
    public void Create_FileRoute_DownstreamAddresses_ShouldUseAddressesInsteadOfRouteHosts()
    {
        // Arrange
        var route = GivenAliasedRoute();
        List<DownstreamHostAndPort> addresses = new() { new("localhost", 5005), new("service-b.internal", 0) };

        // Act
        var actual = _creator.Create(route, new(), addresses);

        // Assert
        Assert.Equal("GET|/api/product|no-host|localhost:5005,service-b.internal:0|no-svc-ns|no-svc-name|NoLoadBalancer|no-lb-key", actual);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_FileRoute_DownstreamAddressesOfAnotherTarget_ShouldCreateAnotherKey()
    {
        // Arrange: the same route, but its alias points to another host after the configuration has been reloaded
        var route = GivenAliasedRoute();
        List<DownstreamHostAndPort> before = new() { new("localhost", 5005) };
        List<DownstreamHostAndPort> after = new() { new("localhost", 5006) };

        // Act
        var keyBefore = _creator.Create(route, new(), before);
        var keyAfter = _creator.Create(route, new(), after);

        // Assert
        Assert.NotEqual(keyBefore, keyAfter);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_FileRoute_DownstreamAddressesEqualToRouteHosts_ShouldCreateTheSameKey()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHost = "my-host",
            UpstreamPathTemplate = "/api/product",
            UpstreamHttpMethod = ["GET", "POST", "PUT"],
            DownstreamHostAndPorts = new()
            {
                new("localhost", 8080),
                new("localhost", 4430),
            },
            LoadBalancerOptions = new() { Type = nameof(LeastConnection), Key = "testy" },
        };
        LoadBalancerOptions options = new(route.LoadBalancerOptions);
        List<DownstreamHostAndPort> addresses = new() { new("localhost", 8080), new("localhost", 4430) };

        // Act
        var expected = _creator.Create(route, options);
        var actual = _creator.Create(route, options, addresses);

        // Assert
        Assert.Equal("GET,POST,PUT|/api/product|my-host|localhost:8080,localhost:4430|no-svc-ns|no-svc-name|LeastConnection|testy", expected);
        Assert.Equal(expected, actual);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_FileRoute_NullDownstreamAddresses_ShouldUseRouteHosts()
    {
        // Arrange
        var route = GivenAliasedRoute();

        // Act
        var actual = _creator.Create(route, new(), null);

        // Assert
        Assert.Equal("GET|/api/product|no-host|{ServiceA}:0|no-svc-ns|no-svc-name|NoLoadBalancer|no-lb-key", actual);
        Assert.Equal(_creator.Create(route, new()), actual);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_FileRoute_EmptyDownstreamAddresses_ShouldHaveNoHostAndPort()
    {
        // Arrange
        var route = GivenAliasedRoute();

        // Act
        var actual = _creator.Create(route, new(), new List<DownstreamHostAndPort>());

        // Assert
        Assert.Equal("GET|/api/product|no-host|no-host-and-port|no-svc-ns|no-svc-name|NoLoadBalancer|no-lb-key", actual);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_FileRoute_DownstreamAddresses_TryStickySession()
    {
        // Arrange
        var route = GivenAliasedRoute();
        LoadBalancerOptions options = new(nameof(CookieStickySessions), "TestKey", null);
        List<DownstreamHostAndPort> addresses = new() { new("localhost", 5005) };

        // Act
        var actual = _creator.Create(route, options, addresses);

        // Assert
        Assert.Equal("CookieStickySessions:TestKey", actual);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_FileRoute_DownstreamAddresses_CustomCreatorShouldFallBackToTheOldOverload()
    {
        // Arrange: a custom creator written before the new overload was introduced
        IRouteKeyCreator custom = new CustomCreator();
        List<DownstreamHostAndPort> addresses = new() { new("localhost", 5005) };

        // Act
        var actual = custom.Create(GivenAliasedRoute(), new(), addresses);

        // Assert
        Assert.Equal("custom", actual);
    }

    private sealed class CustomCreator : IRouteKeyCreator
    {
        public string Create(FileRoute route, LoadBalancerOptions loadBalancing) => "custom";
        public string Create(FileDynamicRoute route, LoadBalancerOptions loadBalancing) => "dynamic";
        public string Create(string serviceNamespace, string serviceName, LoadBalancerOptions loadBalancing) => "service";
    }

    private static FileRoute GivenAliasedRoute() => new()
    {
        UpstreamPathTemplate = "/api/product",
        UpstreamHttpMethod = ["GET"],
        DownstreamHostAndPorts = new() { new("{ServiceA}", 0) },
    };
    #endregion
}
