using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.Responder;
using Ocelot.Values;
using System.Collections.Concurrent;
using System.Collections;
using System.Runtime.CompilerServices;

namespace Ocelot.UnitTests.LoadBalancer;

[Trait("Feat", "336")]
public sealed class CookieStickySessionsTests : UnitTest
{
    private readonly TestableCookieStickySessions _stickySessions;
    private readonly Mock<ILoadBalancer> _loadBalancer;
    private readonly int _defaultExpiryInMs;
    private readonly DefaultHttpContext _httpContext;
    private readonly Mock<ILoadBalancerStickySessionStorage> _sessionStorage;
    private readonly ConcurrentDictionary<string, StickySession> _sessions = new();

    public CookieStickySessionsTests()
    {
        _httpContext = new DefaultHttpContext();
        _loadBalancer = new Mock<ILoadBalancer>();
        _defaultExpiryInMs = 1_000;
        _sessionStorage = new Mock<ILoadBalancerStickySessionStorage>();
        _sessionStorage
            .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, CancellationToken _) =>
                _sessions.TryGetValue(key, out var session) ? session : null);
        _sessionStorage
            .Setup(x => x.SetAsync(
                It.IsAny<string>(),
                It.IsAny<StickySession>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .Returns((string key, StickySession session, TimeSpan _, CancellationToken _) =>
            {
                _sessions[key] = session;
                return Task.CompletedTask;
            });
        _sessionStorage
            .Setup(x => x.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string key, CancellationToken cancellationToken) =>
            {
                _sessions.TryRemove(key, out StickySession _);
                return Task.CompletedTask;
            });
        _stickySessions = new TestableCookieStickySessions(
            _loadBalancer.Object,
            new LoadBalancerOptions(nameof(CookieStickySessions), "sessionid", _defaultExpiryInMs),
            _sessionStorage.Object);
    }

    private void Arrange([CallerMemberName] string serviceName = null)
    {
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerKey(serviceName)
            .Build();
        _httpContext.Items.UpsertDownstreamRoute(route);
    }

    [Fact]
    [Trait("PR", "336")]
    [Trait("Feat", "336")]
    public async Task Should_return_host_and_port()
    {
        Arrange();
        GivenTheLoadBalancerReturns();
        GivenTheDownstreamRequestHasSessionId("321");

        // Act
        var result = await _stickySessions.LeaseAsync(_httpContext);

        // Assert
        Assert.NotNull(result.Data);
    }

    [Fact]
    [Trait("PR", "336")]
    [Trait("Feat", "336")]
    public async Task Should_return_same_host_and_port()
    {
        Arrange();
        GivenTheLoadBalancerReturnsSequence();
        GivenTheDownstreamRequestHasSessionId("321");

        // Act
        var firstHostAndPort = await _stickySessions.LeaseAsync(_httpContext);
        var secondHostAndPort = await _stickySessions.LeaseAsync(_httpContext);

        // Assert
        Assert.Equal(secondHostAndPort.Data.DownstreamHost, firstHostAndPort.Data.DownstreamHost);
        Assert.Equal(secondHostAndPort.Data.DownstreamPort, firstHostAndPort.Data.DownstreamPort);
        _sessionStorage.Verify(
            x => x.SetAsync(
                It.IsAny<string>(),
                It.IsAny<StickySession>(),
                TimeSpan.FromMilliseconds(_defaultExpiryInMs),
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    [Trait("PR", "336")]
    [Trait("Feat", "336")]
    public async Task Should_return_different_host_and_port_if_load_balancer_does()
    {
        Arrange();
        GivenTheLoadBalancerReturnsSequence();

        // When I Make Two Requets With Different Session Values
        var contextOne = new DefaultHttpContext();
        var cookiesOne = new FakeCookies();
        cookiesOne.AddCookie("sessionid", "321");
        contextOne.Request.Cookies = cookiesOne;
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerKey(nameof(Should_return_different_host_and_port_if_load_balancer_does))
            .Build();
        contextOne.Items.UpsertDownstreamRoute(route);

        var contextTwo = new DefaultHttpContext();
        var cookiesTwo = new FakeCookies();
        cookiesTwo.AddCookie("sessionid", "123");
        contextTwo.Request.Cookies = cookiesTwo;
        contextTwo.Items.UpsertDownstreamRoute(route);

        // Act
        var firstHostAndPort = await _stickySessions.LeaseAsync(contextOne);
        var secondHostAndPort = await _stickySessions.LeaseAsync(contextTwo);

        // Assert
        Assert.Equal("one", firstHostAndPort.Data.DownstreamHost);
        Assert.Equal(80, firstHostAndPort.Data.DownstreamPort);
        Assert.Equal("two", secondHostAndPort.Data.DownstreamHost);
        Assert.Equal(80, secondHostAndPort.Data.DownstreamPort);
    }

    [Fact]
    [Trait("PR", "336")]
    [Trait("Feat", "336")]
    public async Task Should_return_error()
    {
        Arrange();
        _loadBalancer.Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new ErrorResponse<ServiceHostAndPort>(new AnyError()));

        // Act
        var result = await _stickySessions.LeaseAsync(_httpContext);

        // Assert
        Assert.True(result.IsError);
    }

    [Fact]
    [Trait("PR", "336")]
    [Trait("Feat", "336")]
    public async Task Should_replace_expired_sticky_session()
    {
        Arrange(nameof(Should_replace_expired_sticky_session));
        GivenTheLoadBalancerReturns();
        GivenTheDownstreamRequestHasSessionId("321");
        GivenTheCachedSessionIsExpired();

        // Act
        await _stickySessions.LeaseAsync(_httpContext);

        // Assert
        _sessionStorage.Verify(
            x => x.RemoveAsync(It.Is<string>(key => key.EndsWith(":321")), It.IsAny<CancellationToken>()),
            Times.Once);
        _loadBalancer.Verify(x => x.LeaseAsync(_httpContext),
            Times.Once);
        _loadBalancer.Verify(x => x.Release(It.IsAny<ServiceHostAndPort>()),
            Times.Never);
    }

    [Fact]
    [Trait("PR", "336")]
    [Trait("Feat", "336")]
    public void Should_release()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort(string.Empty, 0);

        // Act
        _stickySessions.Release(hostAndPort);

        // Assert
        _loadBalancer.Verify(x => x.Release(hostAndPort), Times.Once);
    }

    [Fact]
    [Trait("PR", "2324")]
    [Trait("Feat", "2319")]
    public void Type_Is_CookieStickySessions()
    {
        // Arrange, Act, Assert
        Assert.Equal("CookieStickySessions", _stickySessions.Type);
    }

    [Fact]
    [Trait("PR", "1405")] // https://github.com/ThreeMammals/Ocelot/pull/1405
    [Trait("Feat", "1408")] // https://github.com/ThreeMammals/Ocelot/issues/1408
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_update_injected_session_storage()
    {
        var session = new StickySession(new ServiceHostAndPort("host", 80), DateTime.UtcNow.AddMinutes(1), "key");

        await _stickySessions.InvokeUpdate(session.Key, session);

        _sessionStorage.Verify(
            x => x.SetAsync(session.Key, session, TimeSpan.FromMilliseconds(_defaultExpiryInMs), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_use_injected_session_storage()
    {
        Arrange();
        GivenTheLoadBalancerReturns();
        GivenTheDownstreamRequestHasSessionId("321");

        // Act
        await _stickySessions.LeaseAsync(_httpContext);

        // Assert
        _sessionStorage.Verify(
            x => x.SetAsync(It.Is<string>(key => key.EndsWith(":321")), It.IsAny<StickySession>(), TimeSpan.FromMilliseconds(_defaultExpiryInMs), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("PR", "2465")]
    public async Task Lease_ConcurrentSameCookie_ShouldLeaseDownstreamOnce()
    {
        // Arrange
        const int Requests = 100;
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerKey(nameof(Lease_ConcurrentSameCookie_ShouldLeaseDownstreamOnce))
            .Build();
        var host = new ServiceHostAndPort("host", 80);
        _loadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .Returns(async () =>
            {
                await Task.Delay(10, CancelMe);
                return new OkResponse<ServiceHostAndPort>(host);
            });

        // Act
        var requests = Enumerable.Range(0, Requests)
            .Select(_ =>
            {
                var context = new DefaultHttpContext();
                context.Items.UpsertDownstreamRoute(route);
                var cookies = new FakeCookies();
                cookies.AddCookie("sessionid", "same-cookie");
                context.Request.Cookies = cookies;
                return _stickySessions.LeaseAsync(context);
            })
            .ToArray();
        var responses = await Task.WhenAll(requests);

        // Assert
        Assert.All(responses, response => Assert.Equal(host, response.Data));
        _loadBalancer.Verify(x => x.LeaseAsync(It.IsAny<HttpContext>()), Times.Once);
    }

    [Fact]
    [Trait("PR", "2465")]
    public async Task Lease_DifferentCookies_ShouldNotBlockEachOther()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerKey(nameof(Lease_DifferentCookies_ShouldNotBlockEachOther))
            .Build();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstHost = new ServiceHostAndPort("first", 80);
        var secondHost = new ServiceHostAndPort("second", 80);
        _loadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .Returns((HttpContext context) =>
            {
                if (context.Request.Cookies["sessionid"] == "first")
                {
                    entered.SetResult();
                    return release.Task.ContinueWith<Response<ServiceHostAndPort>>(
                        _ => new OkResponse<ServiceHostAndPort>(firstHost),
                        CancelMe);
                }

                return Task.FromResult<Response<ServiceHostAndPort>>(
                    new OkResponse<ServiceHostAndPort>(secondHost));
            });
        var firstContext = CreateContext(route, "first");
        var secondContext = CreateContext(route, "second");

        // Act
        var first = _stickySessions.LeaseAsync(firstContext);
        await entered.Task;
        var second = await _stickySessions.LeaseAsync(secondContext);

        // Assert
        Assert.Equal(secondHost, second.Data);
        Assert.False(first.IsCompleted);

        release.SetResult();
        Assert.Equal(firstHost, (await first).Data);
    }

    private void GivenTheCachedSessionIsExpired()
    {
        var hostAndPort = new ServiceHostAndPort("999", 999);
        var key = $"{nameof(Should_replace_expired_sticky_session)}:321";
        var expired = new StickySession(hostAndPort, DateTime.UtcNow.AddDays(-1), key);
        _sessions[key] = expired;
    }

    private void GivenTheLoadBalancerReturnsSequence()
    {
        _loadBalancer
            .SetupSequence(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(new ServiceHostAndPort("one", 80)))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(new ServiceHostAndPort("two", 80)));
    }

    private void GivenTheDownstreamRequestHasSessionId(string value)
    {
        var cookies = new FakeCookies();
        cookies.AddCookie("sessionid", value);
        _httpContext.Request.Cookies = cookies;
    }

    private void GivenTheLoadBalancerReturns()
    {
        _loadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(new ServiceHostAndPort(string.Empty, 80)));
    }

    private static DefaultHttpContext CreateContext(DownstreamRoute route, string cookie)
    {
        var context = new DefaultHttpContext();
        var cookies = new FakeCookies();
        cookies.AddCookie("sessionid", cookie);
        context.Request.Cookies = cookies;
        context.Items.UpsertDownstreamRoute(route);
        return context;
    }

    private sealed class TestableCookieStickySessions : CookieStickySessions
    {
        public TestableCookieStickySessions(
            ILoadBalancer loadBalancer,
            LoadBalancerOptions options,
            ILoadBalancerStickySessionStorage storage)
            : base(loadBalancer, options, storage)
        {
        }

        public Task InvokeUpdate(string key, StickySession value)
            => UpdateAsync(key, value);
    }
}

internal class FakeCookies : IRequestCookieCollection
{
    private readonly Dictionary<string, string> _cookies = new();
    public string this[string key] => _cookies[key];
    public int Count => _cookies.Count;
    public ICollection<string> Keys => _cookies.Keys;
    public void AddCookie(string key, string value) => _cookies[key] = value;
    public bool ContainsKey(string key) => _cookies.ContainsKey(key);
    public IEnumerator<KeyValuePair<string, string>> GetEnumerator() => _cookies.GetEnumerator();
    public bool TryGetValue(string key, out string value) => _cookies.TryGetValue(key, out value);
    IEnumerator IEnumerable.GetEnumerator() => _cookies.GetEnumerator();
}
