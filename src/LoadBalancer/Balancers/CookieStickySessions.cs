using Microsoft.AspNetCore.Http;
using Ocelot.Errors;
using Ocelot.Infrastructure;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.Values;

namespace Ocelot.LoadBalancer.Balancers;

public class CookieStickySessions : ILoadBalancer
{
    /// <summary>
    /// Track default ASP.NET Core session idle timeout here: <see href="https://github.com/dotnet/aspnetcore/blob/0585ae7d9f9361bed031ce01e4a2f6eeab7438c4/src/Middleware/Session/src/SessionOptions.cs#L38">SessionOptions.IdleTimeout</see>.
    /// </summary>
    public const int DefSessionExpiryMinutes = 20;
    public static readonly int DefSessionExpiryMilliseconds;

    /// <summary>
    /// Track default ASP.NET Core session cookie name here: <see href="https://github.com/dotnet/aspnetcore/blob/main/src/Middleware/Session/src/SessionDefaults.cs#L14">SessionDefaults.CookieName</see>.
    /// </summary>
    public static readonly string DefSessionCookieName = Microsoft.AspNetCore.Session.SessionDefaults.CookieName;

    static CookieStickySessions()
    {
        DefSessionExpiryMilliseconds = DefSessionExpiryMinutes * (int)TimeSpan.MillisecondsPerMinute;
    }

    private readonly int _keyExpiryInMs;
    private readonly string _cookieName;
    private readonly ILoadBalancer _loadBalancer;
    private readonly IBus<StickySession> _bus;

    private static readonly SemaphoreSlim Locker = new(1, 1);
    private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(1);
    private readonly IStickySessionStorage _storage;

    public string Type => nameof(CookieStickySessions);

    public CookieStickySessions(ILoadBalancer loadBalancer, string cookieName, int keyExpiryInMs, IBus<StickySession> bus, IStickySessionStorage storage)
    {
        _bus = bus;
        _cookieName = cookieName;
        _keyExpiryInMs = keyExpiryInMs;
        _loadBalancer = loadBalancer;
        _storage = storage;
        _bus.Subscribe(CheckExpiry);
    }

    private void CheckExpiry(StickySession sticky)
    {
        // TODO Get test coverage for this
        if (!Locker.Wait(LockTimeout))
            throw new TimeoutException($"Unable to acquire {nameof(CookieStickySessions)} storage lock.");

        try
        {
            if (!_storage.TryGetSession(sticky.Key, out var session) || session.Expiry >= DateTime.UtcNow)
                return;

            _storage.TryRemove(session.Key, out _);
            _loadBalancer.Release(session.HostAndPort);
        }
        finally
        {
            Locker.Release();
        }
    }

    public Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext httpContext)
    {
        var route = httpContext.Items.DownstreamRoute();
        var serviceName = route.LoadBalancerKey;
        var cookie = httpContext.Request.Cookies[_cookieName];
        var key = $"{serviceName}:{cookie}"; // strong key name because of static store
        if (!Locker.Wait(LockTimeout))
        {
            var error = new RequestTimedOutError(new TimeoutException($"Unable to acquire {nameof(CookieStickySessions)} storage lock."));
            return Task.FromResult<Response<ServiceHostAndPort>>(new ErrorResponse<ServiceHostAndPort>(error));
        }

        try
        {
            if (!string.IsNullOrEmpty(key) && _storage.TryGetSession(key, out StickySession cached))
            {
                var updated = new StickySession(cached.HostAndPort, DateTime.UtcNow.AddMilliseconds(_keyExpiryInMs), key);
                UpdateLocked(key, updated);
                return Task.FromResult<Response<ServiceHostAndPort>>(new OkResponse<ServiceHostAndPort>(updated.HostAndPort));
            }

            // There is no value in the store, so lease it now!
            var next = _loadBalancer.LeaseAsync(httpContext).GetAwaiter().GetResult(); // unfortunately the operation must be synchronous
            if (next.IsError)
                return Task.FromResult<Response<ServiceHostAndPort>>(new ErrorResponse<ServiceHostAndPort>(next.Errors));

            var ss = new StickySession(next.Data, DateTime.UtcNow.AddMilliseconds(_keyExpiryInMs), key);
            UpdateLocked(key, ss);
            return Task.FromResult<Response<ServiceHostAndPort>>(new OkResponse<ServiceHostAndPort>(next.Data));
        }
        finally
        {
            Locker.Release();
        }
    }

    protected void Update(string key, StickySession value)
    {
        if (!Locker.Wait(LockTimeout))
            throw new TimeoutException($"Unable to acquire {nameof(CookieStickySessions)} storage lock.");

        try
        {
            UpdateLocked(key, value);
        }
        finally
        {
            Locker.Release();
        }
    }

    private void UpdateLocked(string key, StickySession value)
    {
        _storage.SetSession(key, value);
        _bus.Publish(value, _keyExpiryInMs);
    }

    public void Release(ServiceHostAndPort hostAndPort)
    {
    }
}
