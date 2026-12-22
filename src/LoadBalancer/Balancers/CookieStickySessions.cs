using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Errors;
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

    private readonly LoadBalancerOptions _options;
    private readonly ILoadBalancer _loadBalancer;

    private static readonly SemaphoreSlim Locker = new(1, 1);
    private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(1);
    private readonly ILoadBalancerStickySessionStorage _storage;

    public string Type => nameof(CookieStickySessions);

    public CookieStickySessions(ILoadBalancer loadBalancer, LoadBalancerOptions options, ILoadBalancerStickySessionStorage storage)
    {
        _options = options;
        _loadBalancer = loadBalancer;
        _storage = storage;
    }

    public async Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext httpContext)
    {
        var route = httpContext.Items.DownstreamRoute();
        var serviceName = route.LoadBalancerKey;
        var cookie = httpContext.Request.Cookies[_options.Key];
        var key = $"{serviceName}:{cookie}";
        var cancellationToken = httpContext.RequestAborted;
        if (!await Locker.WaitAsync(LockTimeout, cancellationToken))
        {
            var error = new RequestTimedOutError(new TimeoutException($"Unable to acquire {nameof(CookieStickySessions)} storage lock."));
            return new ErrorResponse<ServiceHostAndPort>(error);
        }

        try
        {
            var cached = await _storage.GetAsync(key, cancellationToken);
            if (cached != null)
            {
                var now = DateTime.UtcNow;
                if (cached.Expiry > now)
                {
                    var updated = new StickySession(cached.HostAndPort, now.AddMilliseconds(_options.ExpiryInMs), key);
                    await UpdateLockedAsync(key, updated, cancellationToken);
                    return new OkResponse<ServiceHostAndPort>(updated.HostAndPort);
                }

                await _storage.RemoveAsync(key, cancellationToken);
            }

            // There is no value in the store, so lease it now!
            var next = await _loadBalancer.LeaseAsync(httpContext);
            if (next.IsError)
                return new ErrorResponse<ServiceHostAndPort>(next.Errors);

            var ss = new StickySession(next.Data, DateTime.UtcNow.AddMilliseconds(_options.ExpiryInMs), key);
            await UpdateLockedAsync(key, ss, cancellationToken);
            return new OkResponse<ServiceHostAndPort>(next.Data);
        }
        finally
        {
            Locker.Release();
        }
    }

    protected async Task UpdateAsync(string key, StickySession value, CancellationToken cancellationToken = default)
    {
        if (!await Locker.WaitAsync(LockTimeout, cancellationToken))
            throw new TimeoutException($"Unable to acquire {nameof(CookieStickySessions)} storage lock.");

        try
        {
            await UpdateLockedAsync(key, value, cancellationToken);
        }
        finally
        {
            Locker.Release();
        }
    }

    private Task UpdateLockedAsync(string key, StickySession value, CancellationToken cancellationToken)
    {
        return _storage.SetAsync(key, value, TimeSpan.FromMilliseconds(_options.ExpiryInMs), cancellationToken);
    }

    public void Release(ServiceHostAndPort hostAndPort)
    {
    }
}
