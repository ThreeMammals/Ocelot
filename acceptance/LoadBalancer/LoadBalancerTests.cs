using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.Configuration;
using Ocelot.Configuration.File;
using Ocelot.DependencyInjection;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Ocelot.ServiceDiscovery;
using Ocelot.Testing.LoadBalancer;
using Ocelot.Testing.Steps;
using Ocelot.Values;

namespace Ocelot.Acceptance.LoadBalancer;

public sealed class LoadBalancerTests : ConcurrentSteps
{
    [Theory]
    [Trait("Bug", "1041")]
    [InlineData(null, 3)]
    [InlineData(60000, 1)]
    public async Task RoundRobin_ShouldSkipRefusedEndpointDuringCooldown(int? cooldown, int expectedFailures)
    {
        var ports = PortFinder.GetPorts(2);
        var route = GivenLbRoute(ports, nameof(RoundRobin));
        route.LoadBalancerOptions.ConnectionRefusedCooldown = cooldown;
        GivenMultipleServiceInstancesAreRunning([DownstreamUrl(ports[0])]);
        GivenThereIsAConfiguration(GivenConfiguration(route));
        GivenOcelotIsRunning(WithAddOcelot);

        int failures = 0;
        for (int i = 0; i < 6; i++)
        {
            await WhenIGetUrlOnTheApiGateway("/");
            if (response.StatusCode == System.Net.HttpStatusCode.BadGateway)
            {
                failures++;
            }
            else
            {
                ThenTheStatusCodeShouldBeOk();
            }
        }

        Assert.Equal(expectedFailures, failures);
        ThenServiceShouldHaveBeenCalledTimes(0, 6 - expectedFailures);
    }

    [Theory]
    [Trait("Feat", "211")] // https://github.com/ThreeMammals/Ocelot/pull/211
    [InlineData(false)] // original scenario, clean config
    [InlineData(true)] // extended scenario using analyzer
    public async Task ShouldLoadBalanceRequestWithLeastConnection(bool withAnalyzer)
    {
        var ports = PortFinder.GetPorts(2);
        var route = GivenLbRoute(ports, withAnalyzer ? nameof(LeastConnectionAnalyzer) : nameof(LeastConnection));
        var configuration = GivenConfiguration(route);
        var downstreamServiceUrls = ports.Select(DownstreamUrl).ToArray();
        LeastConnectionAnalyzer lbAnalyzer = null;
        LeastConnectionAnalyzer getAnalyzer(DownstreamRoute route, IServiceDiscoveryProvider provider)
        {
            //lock (LoadBalancerHouse.SyncRoot) // Note, synch locking is implemented in LoadBalancerHouse
            return lbAnalyzer ??= new LeastConnectionAnalyzerCreator().Create(route, provider)?.Data as LeastConnectionAnalyzer;
        }
        Action<IServiceCollection> withLeastConnectionAnalyzer = (s)
            => s.AddOcelot().AddCustomLoadBalancer<LeastConnectionAnalyzer>(getAnalyzer);
        GivenMultipleServiceInstancesAreRunning(downstreamServiceUrls);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(withAnalyzer ? withLeastConnectionAnalyzer : WithAddOcelot);
        await Task.WhenAll(
            WhenIGetUrlOnTheApiGatewayConcurrently("/", 99));
        ThenAllServicesShouldHaveBeenCalledTimes(99);
        ThenAllServicesCalledOptimisticAmountOfTimes(lbAnalyzer);
        ThenServiceCountersShouldMatchLeasingCounters(lbAnalyzer, ports, 99);
        ThenAllServicesCalledRealisticAmountOfTimes(
#if NET10_0_OR_GREATER
                Bottom(99, ports.Length) - 3, Top(99, ports.Length) + 3
#else
             Bottom(99, ports.Length), Top(99, ports.Length)
#endif
             );
        // ThenServicesShouldHaveBeenCalledTimes(50, 49)) // strict assertion, this is ideal case when load is not high
        Counters.ShouldAllBe(c =>
#if NET10_0_OR_GREATER
                c <= 53 && c >= 46,
#else
            c == 50 || c == 49,
#endif
            CalledTimesMessage()); // LeastConnection algorithm distributes counters as 49/50 or 50/49 depending on thread synchronization
    }

    [Theory]
    [Trait("Bug", "365")] // https://github.com/ThreeMammals/Ocelot/pull/365
    [InlineData(false)] // original scenario, clean config
    [InlineData(true)] // extended scenario using analyzer
    public async Task ShouldLoadBalanceRequestWithRoundRobin(bool withAnalyzer)
    {
        var ports = PortFinder.GetPorts(2);
        var route = GivenLbRoute(ports, withAnalyzer ? nameof(RoundRobinAnalyzer) : nameof(RoundRobin));
        var configuration = GivenConfiguration(route);
        var downstreamServiceUrls = ports.Select(DownstreamUrl).ToArray();
        RoundRobinAnalyzer lbAnalyzer = null;
        RoundRobinAnalyzer getAnalyzer(DownstreamRoute route, IServiceDiscoveryProvider provider)
        {
            //lock (LoadBalancerHouse.SyncRoot) // Note, synch locking is implemented in LoadBalancerHouse
            return lbAnalyzer ??= new RoundRobinAnalyzerCreator().Create(route, provider)?.Data as RoundRobinAnalyzer;
        }
        void WithRoundRobinAnalyzer(IServiceCollection s)
            => s.AddOcelot().AddCustomLoadBalancer<RoundRobinAnalyzer>(getAnalyzer);
        GivenMultipleServiceInstancesAreRunning(downstreamServiceUrls);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(withAnalyzer ? WithRoundRobinAnalyzer : WithAddOcelot);
        await Task.WhenAll(
            WhenIGetUrlOnTheApiGatewayConcurrently("/", 99));
        ThenAllServicesShouldHaveBeenCalledTimes(99);
        ThenAllServicesCalledOptimisticAmountOfTimes(lbAnalyzer);
        ThenServiceCountersShouldMatchLeasingCounters(lbAnalyzer, ports, 99);
        ThenAllServicesCalledRealisticAmountOfTimes(Bottom(99, ports.Length), Top(99, ports.Length));
        ThenServicesShouldHaveBeenCalledTimes(50, 49); // strict assertion
    }

    [Fact]
    [Trait("Feat", "961")] // https://github.com/ThreeMammals/Ocelot/issues/961
    public async Task ShouldLoadBalanceRequestWithCustomLoadBalancer()
    {
        static CustomLoadBalancer GetLoadBalancer(IServiceProvider serviceProvider, DownstreamRoute route, IServiceDiscoveryProvider discoveryProvider)
            => new(discoveryProvider.GetAsync);
        var ports = PortFinder.GetPorts(2);
        var route = GivenLbRoute(ports, nameof(CustomLoadBalancer));
        var configuration = GivenConfiguration(route);
        var downstreamServiceUrls = ports.Select(DownstreamUrl).ToArray();
        Action<IServiceCollection> withCustomLoadBalancer = (s)
            => s.AddOcelot().AddCustomLoadBalancer<CustomLoadBalancer>(GetLoadBalancer);
        GivenMultipleServiceInstancesAreRunning(downstreamServiceUrls);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(withCustomLoadBalancer);
        await Task.WhenAll(
            WhenIGetUrlOnTheApiGatewayConcurrently("/", 50));
        ThenAllServicesShouldHaveBeenCalledTimes(50);
        ThenAllServicesCalledRealisticAmountOfTimes(Bottom(50, ports.Length), Top(50, ports.Length));
        ThenServicesShouldHaveBeenCalledTimes(25, 25); // strict assertion
    }

    [Fact]
    [Trait("Feat", "585")] // https://github.com/ThreeMammals/Ocelot/issues/585
    [Trait("Feat", "2319")] // https://github.com/ThreeMammals/Ocelot/issues/2319
    [Trait("PR", "2324")] // https://github.com/ThreeMammals/Ocelot/pull/2324
    public async Task ShouldApplyGlobalOptions_ForStaticRoutes()
    {
        var ports1 = PortFinder.GetPorts(2);
        var route1 = GivenLbRoute(ports1, upstream: "/route1");
        route1.LoadBalancerOptions = new(); // no load balancing -> use global opts
        var ports2 = PortFinder.GetPorts(2);
        var route2 = GivenLbRoute(ports2, nameof(LeastConnection), "/route2");
        var ports3 = PortFinder.GetPorts(2);
        var route3 = GivenLbRoute(ports3, nameof(NoLoadBalancer), "/noLoadBalancing");

        var configuration = GivenConfiguration(route1, route2, route3); // static routes come to Routes collection
        configuration.GlobalConfiguration.LoadBalancerOptions = new(nameof(RoundRobin));

        var downstreamUrls = ports1.Union(ports2).Union(ports3).Select(DownstreamUrl).ToArray();
        var serviceName = TestName();
        GivenMultipleServiceInstancesAreRunning(downstreamUrls, serviceName);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await Task.WhenAll(
            WhenIGetUrlOnTheApiGatewayConcurrently("/route1", 2));
        await Task.WhenAll(
            WhenIGetUrlOnTheApiGatewayConcurrently("/route2", 5));
        await Task.WhenAll(
            WhenIGetUrlOnTheApiGatewayConcurrently("/noLoadBalancing", 7));
        ThenServicesShouldHaveBeenCalledTimes(1, 1, 3, 2, 7, 0); // main assertion, explanation is below
        ThenServiceShouldHaveBeenCalledTimes(0, 1); // RoundRobin for 2
        ThenServiceShouldHaveBeenCalledTimes(1, 1); // RoundRobin for 2
        ThenServiceShouldHaveBeenCalledTimes(2, 3); // LeastConnection for 5
        ThenServiceShouldHaveBeenCalledTimes(3, 2); // LeastConnection for 5
        ThenServiceShouldHaveBeenCalledTimes(4, 7); // NoLoadBalancer for 7
        ThenServiceShouldHaveBeenCalledTimes(5, 0); // NoLoadBalancer for 7
    }

    [Fact]
    [Trait("Feat", "585")] // https://github.com/ThreeMammals/Ocelot/issues/585
    [Trait("Feat", "2319")] // https://github.com/ThreeMammals/Ocelot/issues/2319
    [Trait("PR", "2324")] // https://github.com/ThreeMammals/Ocelot/pull/2324
    public async Task ShouldApplyGlobalGroupOptionsForStaticRoutesWhenRouteOptsHasAKey()
    {
        // 1st route
        var ports1 = PortFinder.GetPorts(2);
        var route1 = GivenLbRoute(ports1, upstream: "/route1");
        route1.LoadBalancerOptions = null; // 1st route is not balanced
        route1.Key = null; // 1st route is not in the global group

        // 2nd route
        var ports2 = PortFinder.GetPorts(2);
        var route2 = GivenLbRoute(ports2, upstream: "/route2");
        route2.LoadBalancerOptions = null; // 2nd route opts will be applied from global ones
        route2.Key = "R2"; // 2nd route is in the group

        // 3rd route
        var ports3 = PortFinder.GetPorts(2);
        var route3 = GivenLbRoute(ports3, nameof(NoLoadBalancer), "/noLoadBalancing");

        var configuration = GivenConfiguration(route1, route2, route3);
        configuration.GlobalConfiguration.LoadBalancerOptions = new()
        {
            RouteKeys = ["R2"],
            Type = nameof(RoundRobin),
        };

        var serviceName = TestName();
        var downstreamUrls = ports1.Union(ports2).Union(ports3).Select(DownstreamUrl).ToArray();
        GivenMultipleServiceInstancesAreRunning(downstreamUrls, serviceName);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await Task.WhenAll(
            WhenIGetUrlOnTheApiGatewayConcurrently("/route1", 2));
        await Task.WhenAll(
            WhenIGetUrlOnTheApiGatewayConcurrently("/route2", 4));
        await Task.WhenAll(
            WhenIGetUrlOnTheApiGatewayConcurrently("/noLoadBalancing", 5));
        ThenServicesShouldHaveBeenCalledTimes(2, 0, 2, 2, 5, 0); // main assertion, explanation is below
        ThenServiceShouldHaveBeenCalledTimes(0, 2); // NoLoadBalancer for 2
        ThenServiceShouldHaveBeenCalledTimes(1, 0); // NoLoadBalancer for 2
        ThenServiceShouldHaveBeenCalledTimes(2, 2); // RoundRobin for 4
        ThenServiceShouldHaveBeenCalledTimes(3, 2); // RoundRobin for 4
        ThenServiceShouldHaveBeenCalledTimes(4, 5); // NoLoadBalancer for 5
        ThenServiceShouldHaveBeenCalledTimes(5, 0); // NoLoadBalancer for 5
    }

    private sealed class CustomLoadBalancer : ILoadBalancer
    {
        private readonly Func<CancellationToken, Task<IEnumerable<Service>>> _services;
        private static readonly Lock _lock = new();
        private int _last;

        public string Type => nameof(CustomLoadBalancer);
        public CustomLoadBalancer(Func<CancellationToken, Task<IEnumerable<Service>>> services) => _services = services;

        public async Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext httpContext)
        {
            var services = (await _services(httpContext.RequestAborted))?.ToList();
            lock (_lock)
            {
                if (_last >= services.Count) _last = 0;
                var next = services[_last++];
                return new OkResponse<ServiceHostAndPort>(next.HostAndPort);
            }
        }

        public void Release(ServiceHostAndPort hostAndPort) { }
    }

    private FileRoute GivenLbRoute(int[] ports, string loadBalancer = null, string upstream = null)
    {
        var route = GivenRoute(ports[0], upstream: upstream);
        route.DownstreamHostAndPorts = ports.Select(Localhost).ToList();
        route.LoadBalancerOptions = new(loadBalancer ?? nameof(LeastConnection));
        return route;
    }
}
