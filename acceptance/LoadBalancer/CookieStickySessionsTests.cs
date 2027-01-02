using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.Configuration.File;
using Ocelot.DependencyInjection;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Ocelot.Acceptance.LoadBalancer;

[Trait("Feat", "336")] // https://github.com/ThreeMammals/Ocelot/pull/336
public sealed class CookieStickySessionsTests : Steps
{
    private int[] _counters;
    private static readonly Lock SyncLock = new();

    public CookieStickySessionsTests() : base()
    {
        _counters = new int[2];
    }

    [Fact]
    public async Task ShouldUseSameDownstreamHost_ForSingleRouteWithHighLoad()
    {
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route = GivenStickySessionsRoute([port1, port2]);
        var cookieName = route.LoadBalancerOptions.Key;
        var configuration = GivenConfiguration(route);
        GivenProductServiceIsRunning(0, port1);
        GivenProductServiceIsRunning(1, port2);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGatewayMultipleTimes("/", 10, cookieName, Guid.NewGuid().ToString());
        ThenServiceShouldHaveBeenCalledTimes(0, 10); // RoundRobin should return first service with port1
        ThenServiceShouldHaveBeenCalledTimes(1, 0);
    }

    [Fact]
    public async Task ShouldUseDifferentDownstreamHost_ForDoubleRoutesWithDifferentCookies()
    {
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route1 = GivenStickySessionsRoute([port1, port2]);
        var cookieName = route1.LoadBalancerOptions.Key;
        var route2 = GivenStickySessionsRoute([port2, port1], "/test", cookieName + "bestid");
        var configuration = GivenConfiguration(route1, route2);
        GivenProductServiceIsRunning(0, port1);
        GivenProductServiceIsRunning(1, port2);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGatewayWithCookie("/", cookieName, "123"); // both cookies should have different values
        await WhenIGetUrlOnTheApiGatewayWithCookie("/test", cookieName + "bestid", "123"); // stick by cookie value
        ThenServiceShouldHaveBeenCalledTimes(0, 1);
        ThenServiceShouldHaveBeenCalledTimes(1, 1);
    }

    [Fact]
    public async Task ShouldUseSameDownstreamHost_ForDifferentRoutesWithSameCookie()
    {
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route1 = GivenStickySessionsRoute([port1, port2]);
        var cookieName = route1.LoadBalancerOptions.Key;
        var route2 = GivenStickySessionsRoute([port2, port1], "/test", cookieName);
        var configuration = GivenConfiguration(route1, route2);
        GivenProductServiceIsRunning(0, port1);
        GivenProductServiceIsRunning(1, port2);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGatewayWithCookie("/", cookieName, "123");
        await WhenIGetUrlOnTheApiGatewayWithCookie("/test", cookieName, "123");
        ThenServiceShouldHaveBeenCalledTimes(0, 2);
        ThenServiceShouldHaveBeenCalledTimes(1, 0);
    }

    [Fact]
    [Trait("Feat", "585")]
    [Trait("Feat", "2319")]
    [Trait("PR", "2324")] // https://github.com/ThreeMammals/Ocelot/pull/2324
    public async Task ShouldUseGlobalOptions_ForStaticRoutes()
    {
        _counters = new int[5];
        var ports = PortFinder.GetPorts(2);
        var route1 = GivenStickySessionsRoute(ports);
        route1.LoadBalancerOptions = new(); // no load balancing -> use global opts
        var route2 = GivenStickySessionsRoute(ports.Reverse().ToArray(), "/test");
        route1.LoadBalancerOptions = new(); // no load balancing -> use global opts
        var ports2 = PortFinder.GetPorts(2);
        var route3 = GivenStickySessionsRoute(ports2, "/nextSticky", CookieName() + "-nextSticky");
        var port5 = PortFinder.GetRandomPort();
        var route4 = GivenStickySessionsRoute([port5], "/noLoadBalancing"); // this route should not be overwritten by global LB opts
        route4.LoadBalancerOptions.Type = nameof(NoLoadBalancer);

        var testName = TestName();
        var configuration = GivenConfiguration(route1, route2, route3, route4); // static routes come to Routes collection
        configuration.GlobalConfiguration.LoadBalancerOptions = new()
        {
            Type = nameof(CookieStickySessions),
            Key = CookieName(), // !!!
        };
        GivenProductServiceIsRunning(0, ports[0]);
        GivenProductServiceIsRunning(1, ports[1]);
        GivenProductServiceIsRunning(2, ports2[0]);
        GivenProductServiceIsRunning(3, ports2[1]);
        GivenProductServiceIsRunning(4, port5);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGatewayWithCookie("/", CookieName(testName), "123");
        await WhenIGetUrlOnTheApiGatewayWithCookie("/test", CookieName(testName), "123");
        await WhenIGetUrlOnTheApiGatewayMultipleTimes("/nextSticky", 5, CookieName(testName) + "-nextSticky", "333");
        await WhenIGetUrlOnTheApiGatewayMultipleTimes("/noLoadBalancing", 7, "bla-bla-cookie", "bla-bla-value");
        ThenServiceShouldHaveBeenCalledTimes(0, 2);
        ThenServiceShouldHaveBeenCalledTimes(1, 0);
        ThenServiceShouldHaveBeenCalledTimes(2, 5);
        ThenServiceShouldHaveBeenCalledTimes(3, 0);
        ThenServiceShouldHaveBeenCalledTimes(4, 7);
    }

    [Fact]
    [Trait("PR", "1405")] // https://github.com/ThreeMammals/Ocelot/pull/1405
    [Trait("Feat", "1408")] // https://github.com/ThreeMammals/Ocelot/issues/1408
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task ShouldSelectNewDownstreamHost_AfterSessionExpires()
    {
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route = GivenStickySessionsRoute([port1, port2]);
        route.LoadBalancerOptions.Expiry = 50;
        var cookieName = route.LoadBalancerOptions.Key;
        var configuration = GivenConfiguration(route);
        GivenProductServiceIsRunning(0, port1);
        GivenProductServiceIsRunning(1, port2);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();

        await WhenIGetUrlOnTheApiGatewayWithCookie("/", cookieName, "123");
        await Task.Delay(200, CancelMe);
        await WhenIGetUrlOnTheApiGatewayWithCookie("/", cookieName, "123");
        await WhenIGetUrlOnTheApiGatewayWithCookie("/", cookieName, "123");

        ThenServiceShouldHaveBeenCalledTimes(0, 1);
        ThenServiceShouldHaveBeenCalledTimes(1, 2);
    }

    [Fact]
    [Trait("PR", "1405")] // https://github.com/ThreeMammals/Ocelot/pull/1405
    [Trait("Feat", "1408")] // https://github.com/ThreeMammals/Ocelot/issues/1408
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task ShouldProcessParallelRequestsAndRenewExpiredSessions_UnderHighLoad()
    {
        const int requestsPerSecond = 1_000;
        const int expiryInMs = 500;
        const int expirationDelayInMs = 600;
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route = GivenStickySessionsRoute([port1, port2]);
        route.LoadBalancerOptions.Expiry = expiryInMs;
        var cookieName = route.LoadBalancerOptions.Key;
        var configuration = GivenConfiguration(route);
        GivenProductServiceIsRunning(0, port1);
        GivenProductServiceIsRunning(1, port2);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();

        var firstPort = await WhenIGetUrlOnTheApiGatewayAtHighLoad("/", requestsPerSecond, cookieName, "123");
        firstPort.ShouldBe(port1);
        ThenServiceShouldHaveBeenCalledTimes(0, requestsPerSecond);
        ThenServiceShouldHaveBeenCalledTimes(1, 0);

        await Task.Delay(expirationDelayInMs, CancelMe);
        var secondPort = await WhenIGetUrlOnTheApiGatewayAtHighLoad("/", requestsPerSecond, cookieName, "123");
        secondPort.ShouldBe(port2);
        ThenServiceShouldHaveBeenCalledTimes(0, requestsPerSecond);
        ThenServiceShouldHaveBeenCalledTimes(1, requestsPerSecond);

        await Task.Delay(expirationDelayInMs, CancelMe);
        var thirdPort = await WhenIGetUrlOnTheApiGatewayAtHighLoad("/", requestsPerSecond, cookieName, "123");
        thirdPort.ShouldBe(port1);
        ThenServiceShouldHaveBeenCalledTimes(0, requestsPerSecond * 2);
        ThenServiceShouldHaveBeenCalledTimes(1, requestsPerSecond);
    }

    [Fact]
    [Trait("PR", "1405")] // https://github.com/ThreeMammals/Ocelot/pull/1405
    [Trait("Feat", "1408")] // https://github.com/ThreeMammals/Ocelot/issues/1408
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task ShouldUseDistributedCache_ForStickySessions()
    {
        const int requests = 100;
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route = GivenStickySessionsRoute([port1, port2]);
        var cookieName = route.LoadBalancerOptions.Key;
        var configuration = GivenConfiguration(route);
        GivenProductServiceIsRunning(0, port1);
        GivenProductServiceIsRunning(1, port2);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(services => services
            .AddDistributedMemoryCache()
            .AddOcelot()
            .AddStickySessionStorage<DistributedCacheStickySessionStorage>());

        await WhenIGetUrlOnTheApiGatewayMultipleTimes("/", requests, cookieName, "distributed");

        ThenServiceShouldHaveBeenCalledTimes(0, requests);
        ThenServiceShouldHaveBeenCalledTimes(1, 0);
    }

    [Fact]
    [Trait("PR", "2465")] // https://github.com/ThreeMammals/Ocelot/pull/2465
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task ShouldKeepIndependentStickySessions_ForConcurrentCookieValues()
    {
        const int Requests = 50;
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route = GivenStickySessionsRoute([port1, port2]);
        var cookieName = route.LoadBalancerOptions.Key;
        var configuration = GivenConfiguration(route);
        GivenProductServiceIsRunning(0, port1);
        GivenProductServiceIsRunning(1, port2);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();

        var firstCookieRequests = Enumerable.Range(0, Requests)
            .Select(_ => GetDownstreamPortTask("/", cookieName, "first"))
            .ToArray();
        var secondCookieRequests = Enumerable.Range(0, Requests)
            .Select(_ => GetDownstreamPortTask("/", cookieName, "second"))
            .ToArray();
        var ports = await Task.WhenAll(firstCookieRequests.Concat(secondCookieRequests));
        var firstPorts = ports.Take(Requests).ToArray();
        var secondPorts = ports.Skip(Requests).ToArray();

        firstPorts.ShouldAllBe(port => port == firstPorts[0]);
        secondPorts.ShouldAllBe(port => port == secondPorts[0]);
        secondPorts[0].ShouldNotBe(firstPorts[0]);
        ThenServiceShouldHaveBeenCalledTimes(0, Requests);
        ThenServiceShouldHaveBeenCalledTimes(1, Requests);
    }

    private static string CookieName([CallerMemberName] string cookieName = nameof(CookieStickySessionsTests)) => cookieName;

    private FileRoute GivenStickySessionsRoute(int[] ports, string upstream = null, [CallerMemberName] string cookieName = null)
    {
        var route = GivenRoute(ports[0], upstream: upstream ?? "/");
        route.DownstreamHostAndPorts = ports.Select(Localhost).ToList();
        route.LoadBalancerOptions = new()
        {
            Type = nameof(CookieStickySessions),
            Key = cookieName, // !!!
            Expiry = 300_000,
        };
        return route;
    }

    private async Task<int> WhenIGetUrlOnTheApiGatewayAtHighLoad(string url, int times, string cookie, string value)
    {
        var watcher = Stopwatch.StartNew();
        var tasks = Enumerable.Range(0, times)
            .Select(_ => GetDownstreamPortTask(url, cookie, value))
            .ToArray();
        var ports = await Task.WhenAll(tasks);
        watcher.Stop();

        watcher.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(2)); // 1 sec is not enough
        ports.All(port => port == ports[0]).ShouldBeTrue();
        return ports[0];
    }

    private Task WhenIGetUrlOnTheApiGatewayMultipleTimes(string url, int times, string cookie, string value)
    {
        var tasks = new Task[times];
        for (var i = 0; i < times; i++)
        {
            tasks[i] = GetParallelTask(url, cookie, value);
        }

        return Task.WhenAll(tasks);
    }

    private async Task GetParallelTask(string url, string cookie, string value)
    {
        var response = await WhenIGetUrlOnTheApiGateway(url, cookie, value);
        var content = await response.Content.ReadAsStringAsync();
        var count = int.Parse(content);
        count.ShouldBeGreaterThan(0);
    }

    private async Task<int> GetDownstreamPortTask(string url, string cookie, string value)
    {
        var response = await WhenIGetUrlOnTheApiGateway(url, cookie, value);
        response.EnsureSuccessStatusCode();
        var port = int.Parse(response.Headers.GetValues("X-Downstream-Port").Single());
        return port;
    }

    private void ThenServiceShouldHaveBeenCalledTimes(int index, int times)
    {
        _counters[index].ShouldBe(times);
    }

    private void GivenProductServiceIsRunning(int index, int port)
    {
        handler.GivenThereIsAServiceRunningOn(port, async context =>
        {
            try
            {
                string response;
                lock (SyncLock)
                {
                    _counters[index]++;
                    response = _counters[index].ToString();
                }

                context.Response.Headers["X-Downstream-Port"] = port.ToString();
                context.Response.StatusCode = (int)HttpStatusCode.OK;
                await context.Response.WriteAsync(response);
            }
            catch (Exception exception)
            {
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                await context.Response.WriteAsync(exception.StackTrace);
            }
        });
    }
}
