using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Errors;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.Requester;
using Ocelot.Responses;
using Ocelot.Values;
using System.Net.Sockets;

namespace Ocelot.UnitTests.LoadBalancer;

public class LoadBalancerMiddlewareTests : UnitTest
{
    private readonly Mock<ILoadBalancerHouse> _loadBalancerHouse;
    private readonly Mock<ILoadBalancer> _loadBalancer;
    private ServiceHostAndPort _hostAndPort;
    private ErrorResponse<ILoadBalancer> _getLoadBalancerHouseError;
    private ErrorResponse<ServiceHostAndPort> _getHostAndPortError;
    private readonly HttpRequestMessage _downstreamRequest;
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private LoadBalancingMiddleware _middleware;
    private RequestDelegate _next;
    private readonly DefaultHttpContext _httpContext;

    public LoadBalancerMiddlewareTests()
    {
        _httpContext = new DefaultHttpContext();
        _loadBalancer = new Mock<ILoadBalancer>();
        _loadBalancerHouse = new Mock<ILoadBalancerHouse>();
        _downstreamRequest = new HttpRequestMessage(HttpMethod.Get, "http://test.com/");
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _loggerFactory.Setup(x => x.CreateLogger<LoadBalancingMiddleware>()).Returns(_logger.Object);
        _next = context => Task.CompletedTask;

        _loadBalancerHouse.Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_loadBalancer.Object));
    }

    private void Arrange()
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithUpstreamHttpMethod([HttpMethods.Get])
            .Build();
        var serviceProviderConfig = new ServiceProviderConfigurationBuilder()
            .Build();
        GivenTheDownStreamUrlIs("http://my.url/abc?q=123");
        GivenTheConfigurationIs(serviceProviderConfig);
        GivenTheDownStreamRouteIs(downstreamRoute, new List<PlaceholderNameAndValue>());
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_call_scoped_data_repository_correctly()
    {
        Arrange();

        // Arrange
        _hostAndPort = new ServiceHostAndPort("127.0.0.1", 80);
        _loadBalancer.Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(_hostAndPort));

        // Act
        _middleware = new LoadBalancingMiddleware(_next, _loggerFactory.Object, _loadBalancerHouse.Object);
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.Equal("http://127.0.0.1:80/abc?q=123", _httpContext.Items.DownstreamRequest().ToHttpRequestMessage().RequestUri.OriginalString);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_set_pipeline_error_if_cannot_get_load_balancer()
    {
        Arrange();

        // Arrange
        _getLoadBalancerHouseError = new ErrorResponse<ILoadBalancer>(new List<Error>
        {
            new UnableToFindLoadBalancerError("unabe to find load balancer for bah"),
        });
        _loadBalancerHouse.Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(_getLoadBalancerHouseError);

        // Act
        _middleware = new LoadBalancingMiddleware(_next, _loggerFactory.Object, _loadBalancerHouse.Object);
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.True(_httpContext.Items.Errors().Count > 0);
        Assert.Equal(_getLoadBalancerHouseError.Errors, _httpContext.Items.Errors());
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_set_pipeline_error_if_cannot_get_least()
    {
        Arrange();

        // Arrange An Error
        _getHostAndPortError = new ErrorResponse<ServiceHostAndPort>(new List<Error> { new ServicesAreNullError("services were null for bah") });
        _loadBalancer.Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
           .ReturnsAsync(_getHostAndPortError);

        // Act
        _middleware = new LoadBalancingMiddleware(_next, _loggerFactory.Object, _loadBalancerHouse.Object);
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.True(_httpContext.Items.Errors().Count > 0);
        Assert.Equal(_getHostAndPortError.Errors, _httpContext.Items.Errors());
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_set_scheme()
    {
        Arrange();

        // Arrange Ok
        _loadBalancer.Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(new ServiceHostAndPort("abc", 123, "https")));

        // Act
        _middleware = new LoadBalancingMiddleware(_next, _loggerFactory.Object, _loadBalancerHouse.Object);
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.Equal("abc", _httpContext.Items.DownstreamRequest().Host);
        Assert.Equal(123, _httpContext.Items.DownstreamRequest().Port);
        Assert.Equal("https", _httpContext.Items.DownstreamRequest().Scheme);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task ShouldNot_LogDebug_WhenNextMiddlewareThrownException()
    {
        Arrange();
        _next = (context) => throw new NotImplementedException("NextMiddleware");

        // Arrange Ok
        _loadBalancer.Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(new ServiceHostAndPort("abc", 123, "https")));
        _logger.Setup(x => x.LogDebug(It.IsAny<string>())).Verifiable();

        // Act
        _middleware = new LoadBalancingMiddleware(_next, _loggerFactory.Object, _loadBalancerHouse.Object);
        var action = () => _middleware.Invoke(_httpContext);
        var ex = await Assert.ThrowsAsync<NotImplementedException>(action);
        Assert.Equal("NextMiddleware", ex.Message);
        _logger.Verify(x => x.LogDebug(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData(SocketError.ConnectionRefused, 60000, true)]
    [InlineData(SocketError.ConnectionRefused, 0, false)]
    [InlineData(SocketError.ConnectionReset, 60000, false)]
    [Trait("Bug", "1041")]
    public async Task Should_only_skip_refused_connections_when_enabled(SocketError error, int cooldown, bool skip)
    {
        Arrange();
        var services = new Service[]
        {
            new("first", new("localhost", 5001), "", "", []),
            new("second", new("localhost", 5002), "", "", []),
        };
        var balancer = new RoundRobin(_ => Task.FromResult<IEnumerable<Service>>(services), $"{error}-{cooldown}")
        {
            ConnectionRefusedCooldownInMs = cooldown,
        };
        _loadBalancerHouse.Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(balancer));
        _next = context =>
        {
            var exception = new HttpRequestException("Connection failed", new SocketException((int)error));
            context.Items.SetError(new ConnectionToDownstreamServiceError(exception));
            return Task.CompletedTask;
        };
        _middleware = new LoadBalancingMiddleware(_next, _loggerFactory.Object, _loadBalancerHouse.Object);

        await _middleware.Invoke(_httpContext);

        Assert.IsType<ConnectionToDownstreamServiceError>(Assert.Single(_httpContext.Items.Errors()));
        Assert.Equal(services[1].HostAndPort, (await balancer.LeaseAsync(_httpContext)).Data);
        Assert.Equal(services[skip ? 1 : 0].HostAndPort, (await balancer.LeaseAsync(_httpContext)).Data);
    }

    private void GivenTheConfigurationIs(ServiceProviderConfiguration config)
    {
        var configuration = new InternalConfiguration()
        {
            ServiceProviderConfiguration = config,
        };
        _httpContext.Items.SetIInternalConfiguration(configuration);
    }

    private void GivenTheDownStreamUrlIs(string downstreamUrl)
    {
        _downstreamRequest.RequestUri = new Uri(downstreamUrl);
        _httpContext.Items.UpsertDownstreamRequest(new DownstreamRequest(_downstreamRequest));
    }

    private void GivenTheDownStreamRouteIs(DownstreamRoute downstreamRoute, List<PlaceholderNameAndValue> placeholder)
    {
        _httpContext.Items.UpsertTemplatePlaceholderNameAndValues(placeholder);
        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }
}
