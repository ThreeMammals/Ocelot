using Microsoft.AspNetCore.Http;
using Ocelot.Configuration.Builder;
using Ocelot.Infrastructure;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.Responder;
using Ocelot.Values;
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Ocelot.UnitTests.LoadBalancer;

[Trait("Feat", "336")]
public sealed class CookieStickySessionsTests : UnitTest
{
    private readonly TestableCookieStickySessions _stickySessions;
    private readonly Mock<ILoadBalancer> _loadBalancer;
    private readonly int _defaultExpiryInMs;
    private readonly FakeBus<StickySession> _bus;
    private readonly DefaultHttpContext _httpContext;
    private readonly Mock<IStickySessionStorage> _sessionStorage;
    private readonly Dictionary<string, StickySession> _sessions = new();

    public CookieStickySessionsTests()
    {
        _httpContext = new DefaultHttpContext();
        _bus = new FakeBus<StickySession>();
        _loadBalancer = new Mock<ILoadBalancer>();
        _defaultExpiryInMs = 0;
        _sessionStorage = new Mock<IStickySessionStorage>();
        _sessionStorage
            .Setup(x => x.TryGetSession(It.IsAny<string>(), out It.Ref<StickySession>.IsAny))
            .Returns((string key, out StickySession session) => _sessions.TryGetValue(key, out session));
        _sessionStorage
            .Setup(x => x.SetSession(It.IsAny<string>(), It.IsAny<StickySession>()))
            .Callback<string, StickySession>((key, session) => _sessions[key] = session);
        _sessionStorage
            .Setup(x => x.TryRemove(It.IsAny<string>(), out It.Ref<StickySession>.IsAny))
            .Returns((string key, out StickySession session) => _sessions.Remove(key, out session));
        _stickySessions = new TestableCookieStickySessions(_loadBalancer.Object, "sessionid", _defaultExpiryInMs, _bus, _sessionStorage.Object);
    }

    private void Arrange([CallerMemberName] string serviceName = null)
    {
        var route = new DownstreamRouteBuilder()
            .WithLoadBalancerKey(serviceName)
            .Build();
        _httpContext.Items.UpsertDownstreamRoute(route);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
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
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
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
        Assert.Equal(2, _bus.Messages.Count);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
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
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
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
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_expire_sticky_session()
    {
        Arrange(nameof(Should_expire_sticky_session));
        GivenTheLoadBalancerReturns();
        GivenTheDownstreamRequestHasSessionId("321");

        // Act
        var result = await _stickySessions.LeaseAsync(_httpContext);
        GivenIHackAMessageInWithAPastExpiry();
        _bus.Process();

        // Assert
        _loadBalancer.Verify(x => x.Release(It.IsAny<ServiceHostAndPort>()), Times.Once);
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
        _sessionStorage.Verify(x => x.SetSession(
            It.Is<string>(key => key.EndsWith(":321")),
            It.IsAny<StickySession>()), Times.Once);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_update_injected_session_storage()
    {
        var session = new StickySession(new ServiceHostAndPort("host", 80), DateTime.UtcNow.AddMinutes(1), "key");

        _stickySessions.InvokeUpdate(session.Key, session);

        _sessionStorage.Verify(x => x.SetSession(session.Key, session), Times.Once);
        Assert.Contains(session, _bus.Messages);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_return_timeout_error_when_storage_lock_is_unavailable()
    {
        Arrange();
        var locker = GetStorageLock();
        locker.Wait();
        try
        {
            var result = await _stickySessions.LeaseAsync(_httpContext);

            Assert.True(result.IsError);
        }
        finally
        {
            locker.Release();
        }
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_throw_when_expiry_check_cannot_acquire_storage_lock()
    {
        var locker = GetStorageLock();
        locker.Wait();
        try
        {
            _bus.Publish(new StickySession(
                new ServiceHostAndPort("host", 80),
                DateTime.UtcNow.AddMinutes(-1),
                "key"), 0);

            Assert.Throws<TimeoutException>(() => _bus.Process());
        }
        finally
        {
            locker.Release();
        }
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_throw_when_update_cannot_acquire_storage_lock()
    {
        var session = new StickySession(new ServiceHostAndPort("host", 80), DateTime.UtcNow.AddMinutes(1), "key");
        var locker = GetStorageLock();
        locker.Wait();
        try
        {
            Assert.Throws<TimeoutException>(() => _stickySessions.InvokeUpdate(session.Key, session));
        }
        finally
        {
            locker.Release();
        }
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_release()
    {
        // Arrange, Act, Assert
        _stickySessions.Release(new ServiceHostAndPort(string.Empty, 0));
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Type_Is_CookieStickySessions()
    {
        // Arrange, Act, Assert
        Assert.Equal("CookieStickySessions", _stickySessions.Type);
    }

    private void GivenIHackAMessageInWithAPastExpiry()
    {
        var hostAndPort = new ServiceHostAndPort("999", 999);
        var key = $"{nameof(Should_expire_sticky_session)}:321";
        var expired = new StickySession(hostAndPort, DateTime.UtcNow.AddDays(-1), key);
        _sessionStorage.Object.SetSession(key, expired);
        _bus.Publish(expired, 0);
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

    private static SemaphoreSlim GetStorageLock()
        => (SemaphoreSlim)typeof(CookieStickySessions)
            .GetField("Locker", BindingFlags.Static | BindingFlags.NonPublic)
            .GetValue(null);

    private sealed class TestableCookieStickySessions : CookieStickySessions
    {
        public TestableCookieStickySessions(
            ILoadBalancer loadBalancer,
            string cookieName,
            int keyExpiryInMs,
            IBus<StickySession> bus,
            IStickySessionStorage storage)
            : base(loadBalancer, cookieName, keyExpiryInMs, bus, storage)
        {
        }

        public void InvokeUpdate(string key, StickySession value)
            => Update(key, value);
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

internal class FakeBus<T> : IBus<T>
{
    public FakeBus()
    {
        Messages = new List<T>();
        Subscriptions = new List<Action<T>>();
    }

    public List<T> Messages { get; }
    public List<Action<T>> Subscriptions { get; }

    public void Subscribe(Action<T> action) => Subscriptions.Add(action);
    public void Publish(T message, int delay) => Messages.Add(message);

    public void Process()
    {
        foreach (var message in Messages)
        {
            foreach (var subscription in Subscriptions)
            {
                subscription(message);
            }
        }
    }
}
