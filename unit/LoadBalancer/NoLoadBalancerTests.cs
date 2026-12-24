using Microsoft.AspNetCore.Http;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.Responses;
using Ocelot.Values;

namespace Ocelot.UnitTests.LoadBalancer;

public class NoLoadBalancerTests : UnitTest
{
    private readonly List<Service> _services;
    private NoLoadBalancer _loadBalancer;
    private Response<ServiceHostAndPort> _result;

    public NoLoadBalancerTests()
    {
        _services = new List<Service>();
        _loadBalancer = new NoLoadBalancer(_ => Task.FromResult<IEnumerable<Service>>(_services));
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_return_host_and_port()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("127.0.0.1", 80);
        var services = new List<Service>
        {
            new("product", hostAndPort, string.Empty, string.Empty, Array.Empty<string>()),
        };
        _services.AddRange(services);

        // Act
        _result = await _loadBalancer.LeaseAsync(new DefaultHttpContext());

        // Assert
        Assert.Equal(hostAndPort, _result.Data);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_return_error_if_no_services()
    {
        // Arrange, Act
        _result = await _loadBalancer.LeaseAsync(new DefaultHttpContext());

        // Assert
        Assert.True(_result.IsError);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_return_error_if_no_services_then_when_services_available_return_host_and_port()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("127.0.0.1", 80);

        var services = new List<Service>
        {
            new("product", hostAndPort, string.Empty, string.Empty, Array.Empty<string>()),
        };

        // Act
        _result = await _loadBalancer.LeaseAsync(new DefaultHttpContext());
        Assert.True(_result.IsError);
        _services.AddRange(services);

        // Act
        _result = await _loadBalancer.LeaseAsync(new DefaultHttpContext());
        Assert.Equal(hostAndPort, _result.Data);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_return_error_if_null_services()
    {
        // Arrange
        _loadBalancer = new NoLoadBalancer(_ => Task.FromResult((IEnumerable<Service>)null));

        // Act
        _result = await _loadBalancer.LeaseAsync(new DefaultHttpContext());

        // Assert
        Assert.True(_result.IsError);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Release()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("127.0.0.1", 80);
        var services = new List<Service>
        {
            new("product", hostAndPort, string.Empty, string.Empty, Array.Empty<string>()),
        };
        _services.AddRange(services);
        _result = await _loadBalancer.LeaseAsync(new DefaultHttpContext());

        // Act
        _loadBalancer.Release(hostAndPort);
    }
}
