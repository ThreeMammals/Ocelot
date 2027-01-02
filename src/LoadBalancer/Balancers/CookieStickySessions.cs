using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.Values;
using System.Collections.Concurrent;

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
    private readonly ConcurrentDictionary<string, Lazy<Task<Response<ServiceHostAndPort>>>> _pending;
    private readonly ILoadBalancerStickySessionStorage _storage;

    public string Type => nameof(CookieStickySessions);

    public CookieStickySessions(ILoadBalancer loadBalancer, LoadBalancerOptions options, ILoadBalancerStickySessionStorage storage)
    {
        _options = options;
        _loadBalancer = loadBalancer;
        _storage = storage;
        _pending = new();
    }

    public async Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext context)
    {
        var route = context.Items.DownstreamRoute();
        var serviceName = route.LoadBalancerKey;
        var cookie = context.Request.Cookies[_options.Key];
        var key = $"{serviceName}:{cookie}";
        var cancellationToken = context.RequestAborted;
        var candidate = new Lazy<Task<Response<ServiceHostAndPort>>>(
            () => ResolveSessionAsync(context, key, cancellationToken),
            LazyThreadSafetyMode.ExecutionAndPublication);
        var pending = _pending.GetOrAdd(key, candidate);
        try
        {
            return await pending.Value;
        }
        finally
        {
            _ = _pending.TryRemove(new(key, pending));
        }
    }

    private async Task<Response<ServiceHostAndPort>> ResolveSessionAsync(HttpContext context, string key, CancellationToken cancellationToken)
    {
        var cached = await _storage.GetAsync(key, cancellationToken);
        if (cached != null)
        {
            if (cached.Expiry > DateTime.UtcNow)
            {
                var refreshed = new StickySession(cached.HostAndPort, DateTime.UtcNow.AddMilliseconds(_options.ExpiryInMs), key);
                await _storage.SetAsync(key, refreshed, TimeSpan.FromMilliseconds(_options.ExpiryInMs), cancellationToken);
                return new OkResponse<ServiceHostAndPort>(refreshed.HostAndPort);
            }

            await _storage.RemoveAsync(key, cancellationToken);
        }

        var next = await _loadBalancer.LeaseAsync(context);
        if (next.IsError)
            return new ErrorResponse<ServiceHostAndPort>(next.Errors);

        var session = new StickySession(next.Data, DateTime.UtcNow.AddMilliseconds(_options.ExpiryInMs), key);
        await _storage.SetAsync(key, session, TimeSpan.FromMilliseconds(_options.ExpiryInMs), cancellationToken);
        return new OkResponse<ServiceHostAndPort>(next.Data);
    }

    protected Task UpdateAsync(string key, StickySession value, CancellationToken cancellationToken = default)
        => _storage.SetAsync(key, value, TimeSpan.FromMilliseconds(_options.ExpiryInMs), cancellationToken);

    public void Release(ServiceHostAndPort hostAndPort)
        => _loadBalancer.Release(hostAndPort);
}
