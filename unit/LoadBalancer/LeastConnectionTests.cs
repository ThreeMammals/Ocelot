using Microsoft.AspNetCore.Http;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.Values;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.LoadBalancer;
using System.Collections.Concurrent;
using System.Reflection;

namespace Ocelot.UnitTests.LoadBalancer;

public class LeastConnectionTests : UnitTest
{
    private LeastConnection _leastConnection;
    private readonly Random _random;
    private readonly DefaultHttpContext _httpContext;

    public LeastConnectionTests()
    {
        _httpContext = new();
        _random = new();
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_be_able_to_lease_and_release_concurrently()
    {
        const string ServiceName = "products";
        var availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
            new(ServiceName, new ServiceHostAndPort("127.0.0.2", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };
        _leastConnection = new LeastConnection(_ => Task.FromResult<IEnumerable<Service>>(availableServices), ServiceName);

        var tasks = new Task[100];
        for (var i = 0; i < tasks.Length; i++)
        {
            tasks[i] = LeaseDelayAndRelease();
        }

        await Task.WhenAll(tasks);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_handle_service_returning_to_available()
    {
        const string ServiceName = "products";

        var availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
            new(ServiceName, new ServiceHostAndPort("127.0.0.2", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };

        _leastConnection = new LeastConnection(_ => Task.FromResult<IEnumerable<Service>>(availableServices), ServiceName);

        var hostAndPortOne = await _leastConnection.LeaseAsync(_httpContext);
        Assert.Equal("127.0.0.1", hostAndPortOne.Data.DownstreamHost);
        var hostAndPortTwo = await _leastConnection.LeaseAsync(_httpContext);
        Assert.Equal("127.0.0.2", hostAndPortTwo.Data.DownstreamHost);
        _leastConnection.Release(hostAndPortOne.Data);
        _leastConnection.Release(hostAndPortTwo.Data);

        availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };

        hostAndPortOne = await _leastConnection.LeaseAsync(_httpContext);
        Assert.Equal("127.0.0.1", hostAndPortOne.Data.DownstreamHost);
        hostAndPortTwo = await _leastConnection.LeaseAsync(_httpContext);
        Assert.Equal("127.0.0.1", hostAndPortTwo.Data.DownstreamHost);
        _leastConnection.Release(hostAndPortOne.Data);
        _leastConnection.Release(hostAndPortTwo.Data);

        availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
            new(ServiceName, new ServiceHostAndPort("127.0.0.2", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };

        hostAndPortOne = await _leastConnection.LeaseAsync(_httpContext);
        Assert.Equal("127.0.0.1", hostAndPortOne.Data.DownstreamHost);
        hostAndPortTwo = await _leastConnection.LeaseAsync(_httpContext);
        Assert.Equal("127.0.0.2", hostAndPortTwo.Data.DownstreamHost);
        _leastConnection.Release(hostAndPortOne.Data);
        _leastConnection.Release(hostAndPortTwo.Data);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_get_next_url()
    {
        // Arrange
        const string ServiceName = "products";
        var hostAndPort = new ServiceHostAndPort("localhost", 80);
        var availableServices = new List<Service>
        {
            new(ServiceName, hostAndPort, string.Empty, string.Empty, Array.Empty<string>()),
        };
        _leastConnection = new LeastConnection(_ => Task.FromResult<IEnumerable<Service>>(availableServices), ServiceName);

        // Act
        var result = await _leastConnection.LeaseAsync(_httpContext);

        // Assert
        Assert.Equal(hostAndPort.DownstreamHost, result.Data.DownstreamHost);
        Assert.Equal(hostAndPort.DownstreamPort, result.Data.DownstreamPort);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_serve_from_service_with_least_connections()
    {
        const string ServiceName = "products";
        var availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
            new(ServiceName, new ServiceHostAndPort("127.0.0.2", 80), string.Empty, string.Empty, Array.Empty<string>()),
            new(ServiceName, new ServiceHostAndPort("127.0.0.3", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };

        _leastConnection = new LeastConnection(_ => Task.FromResult<IEnumerable<Service>>(availableServices), ServiceName);

        var response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[0].HostAndPort.DownstreamHost, response.Data.DownstreamHost);

        response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[1].HostAndPort.DownstreamHost, response.Data.DownstreamHost);

        response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[2].HostAndPort.DownstreamHost, response.Data.DownstreamHost);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_build_connections_per_service()
    {
        const string ServiceName = "products";
        var availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
            new(ServiceName, new ServiceHostAndPort("127.0.0.2", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };

        _leastConnection = new LeastConnection(_ => Task.FromResult<IEnumerable<Service>>(availableServices), ServiceName);

        var response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[0].HostAndPort.DownstreamHost, response.Data.DownstreamHost);

        response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[1].HostAndPort.DownstreamHost, response.Data.DownstreamHost);

        response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[0].HostAndPort.DownstreamHost, response.Data.DownstreamHost);

        response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[1].HostAndPort.DownstreamHost, response.Data.DownstreamHost);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_release_connection()
    {
        const string ServiceName = "products";
        var availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
            new(ServiceName, new ServiceHostAndPort("127.0.0.2", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };

        _leastConnection = new LeastConnection(_ => Task.FromResult<IEnumerable<Service>>(availableServices), ServiceName);

        var response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[0].HostAndPort.DownstreamHost, response.Data.DownstreamHost);

        response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[1].HostAndPort.DownstreamHost, response.Data.DownstreamHost);

        response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[0].HostAndPort.DownstreamHost, response.Data.DownstreamHost);

        response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[1].HostAndPort.DownstreamHost, response.Data.DownstreamHost);

        //release this so 2 should have 1 connection and we should get 2 back as our next host and port
        _leastConnection.Release(availableServices[1].HostAndPort);

        response = await _leastConnection.LeaseAsync(_httpContext);

        Assert.Equal(availableServices[1].HostAndPort.DownstreamHost, response.Data.DownstreamHost);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_return_error_if_services_are_null()
    {
        // Arrange
        const string ServiceName = "products";
        var hostAndPort = new ServiceHostAndPort("localhost", 80);
        _leastConnection = new LeastConnection(_ => Task.FromResult((IEnumerable<Service>)null), ServiceName);

        // Act
        var result = await _leastConnection.LeaseAsync(_httpContext);

        // Assert
        Assert.True(result.IsError);
        Assert.IsType<ServicesAreNullError>(result.Errors[0]);
    }

    [Fact]
    [Trait("PR", "28")]
    [Trait("Feat", "17")]
    public async Task Should_return_error_if_services_are_empty()
    {
        // Arrange
        const string ServiceName = "products";
        _leastConnection = new LeastConnection(_ => Task.FromResult<IEnumerable<Service>>(new List<Service>()), ServiceName);

        // Act
        var result = await _leastConnection.LeaseAsync(_httpContext);

        // Assert
        Assert.True(result.IsError);
        Assert.IsType<ServicesAreNullError>(result.Errors[0]);
    }

    [Fact]
    [Trait("PR", "2324")]
    [Trait("Feat", "2319")]
    public async Task OnLeased()
    {
        // Arrange
        const string ServiceName = "products";
        var availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };
        var leastConnection = new TestLeastConnection(_ => Task.FromResult<IEnumerable<Service>>(availableServices), ServiceName);

        // Act
        var result = await leastConnection.LeaseAsync(_httpContext);

        // Assert
        Assert.NotEmpty(leastConnection.Events);
        var args = Assert.Single(leastConnection.Events);
        Assert.Equal(ServiceName, args.Service.Name);
    }

    [Fact]
    [Trait("PR", "2465")]
    public async Task Lease_DifferentInstancesWithSameServices_ShouldTrackConnectionsIndependently()
    {
        // Arrange
        const string ServiceName = "products";
        var availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
            new(ServiceName, new ServiceHostAndPort("127.0.0.2", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };
        var first = new LeastConnection(_ => Task.FromResult<IEnumerable<Service>>(availableServices), ServiceName);
        var second = new LeastConnection(_ => Task.FromResult<IEnumerable<Service>>(availableServices), ServiceName);

        // Act
        await first.LeaseAsync(_httpContext);
        var firstSecond = await first.LeaseAsync(_httpContext);
        var secondFirst = await second.LeaseAsync(_httpContext);

        // Assert
        Assert.Equal(availableServices[1].HostAndPort, firstSecond.Data);
        Assert.Equal(availableServices[0].HostAndPort, secondFirst.Data);
    }

    [Fact]
    [Trait("PR", "2465")]
    public async Task Release_EquivalentHostAndPortInstance_ShouldUseConcurrentDictionaryKey()
    {
        // Arrange
        const string ServiceName = "products";
        var availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80, Uri.UriSchemeHttp), string.Empty, string.Empty, Array.Empty<string>()),
            new(ServiceName, new ServiceHostAndPort("127.0.0.2", 80, Uri.UriSchemeHttp), string.Empty, string.Empty, Array.Empty<string>()),
        };
        var leastConnection = new LeastConnection(
            _ => Task.FromResult<IEnumerable<Service>>(availableServices),
            ServiceName);

        // Act
        var first = await leastConnection.LeaseAsync(_httpContext);
        await leastConnection.LeaseAsync(_httpContext);
        var equivalent = new ServiceHostAndPort(first.Data);
        leastConnection.Release(equivalent);
        var next = await leastConnection.LeaseAsync(_httpContext);

        // Assert
        Assert.Equal(first.Data.GetHashCode(), equivalent.GetHashCode());
        Assert.Equal(first.Data, next.Data);
    }

    [Fact]
    [Trait("PR", "2465")]
    public async Task Lease_BlockedEventSubscriber_ShouldNotBlockOtherLeases()
    {
        // Arrange
        const string ServiceName = "products";
        var availableServices = new List<Service>
        {
            new(ServiceName, new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
            new(ServiceName, new ServiceHostAndPort("127.0.0.2", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };
        var leastConnection = new LeastConnection(
            _ => Task.FromResult<IEnumerable<Service>>(availableServices),
            ServiceName);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int invocations = 0;
        leastConnection.Leased += (_, _) =>
        {
            if (Interlocked.Increment(ref invocations) == 1)
            {
                entered.TrySetResult();
                release.Task.GetAwaiter().GetResult();
            }
        };

        // Act
        var first = Task.Run(() => leastConnection.LeaseAsync(_httpContext));
        await entered.Task;
        var second = leastConnection.LeaseAsync(_httpContext);

        // Assert
        var completed = await second.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
        Assert.NotNull(completed.Data);
        release.SetResult();
        await first;
    }

    [Fact]
    [Trait("PR", "2465")]
    public async Task Release_UnknownOrZeroHost_ShouldNotChangeConnections()
    {
        // Arrange
        var availableServices = new List<Service>
        {
            new("products", new ServiceHostAndPort("127.0.0.1", 80), string.Empty, string.Empty, Array.Empty<string>()),
        };
        var leastConnection = new LeastConnection(
            _ => Task.FromResult<IEnumerable<Service>>(availableServices),
            "products");
        var unknown = new ServiceHostAndPort("127.0.0.99", 80);
        var leased = await leastConnection.LeaseAsync(_httpContext);
        var field = typeof(LeastConnection).GetField("_leases", BindingFlags.Instance | BindingFlags.NonPublic);
        var leases = field.GetValue(leastConnection) as ConcurrentDictionary<ServiceHostAndPort, int>;

        // Act
        leastConnection.Release(unknown);
        leastConnection.Release(leased.Data);
        leastConnection.Release(leased.Data);

        // Assert
        Assert.Equal(0, leases[leased.Data]);
    }

    private async Task LeaseDelayAndRelease()
    {
        var hostAndPort = await _leastConnection.LeaseAsync(_httpContext);
        await Task.Delay(_random.Next(1, 100));
        _leastConnection.Release(hostAndPort.Data);
    }
}

internal sealed class TestLeastConnection : LeastConnection, ILoadBalancer
{
    public readonly List<LeaseEventArgs> Events = new();
    public TestLeastConnection(Func<CancellationToken, Task<IEnumerable<Service>>> services, string serviceName)
        : base(services, serviceName) => Leased += Me_Leased;
    private void Me_Leased(object sender, LeaseEventArgs args) => Events.Add(args);
}
