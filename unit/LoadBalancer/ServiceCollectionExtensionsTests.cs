using Microsoft.Extensions.DependencyInjection;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Interfaces;

namespace Ocelot.UnitTests.LoadBalancer;

[Trait("PR", "1405")] // https://github.com/ThreeMammals/Ocelot/pull/1405
[Trait("Feat", "1408")] // https://github.com/ThreeMammals/Ocelot/issues/1408
[Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
public class ServiceCollectionExtensionsTests : UnitTest
{
    [Fact]
    public void AddOcelotLoadBalancerStickySessionStorage_RegistersCustomImplementation()
    {
        var services = new ServiceCollection()
            .AddSingleton<ILoadBalancerStickySessionStorage, OriginalStickySessionStorage>();

        var actual = services.AddOcelotLoadBalancerStickySessionStorage<CustomStickySessionStorage>();
        using var provider = services.BuildServiceProvider();

        Assert.Same(services, actual);
        Assert.IsType<CustomStickySessionStorage>(
            provider.GetRequiredService<ILoadBalancerStickySessionStorage>());
        Assert.Single(provider.GetServices<ILoadBalancerStickySessionStorage>());
    }

    [Fact]
    public void AddOcelotStickySessionStorage_RegistersCustomImplementation()
    {
        var services = new ServiceCollection()
            .AddSingleton<ILoadBalancerStickySessionStorage, OriginalStickySessionStorage>();

        var actual = services.AddOcelotStickySessionStorage<CustomStickySessionStorage>();
        using var provider = services.BuildServiceProvider();

        Assert.Same(services, actual);
        Assert.IsType<CustomStickySessionStorage>(
            provider.GetRequiredService<ILoadBalancerStickySessionStorage>());
        Assert.Single(provider.GetServices<ILoadBalancerStickySessionStorage>());
    }

    private sealed class OriginalStickySessionStorage : CustomStickySessionStorage
    {
    }

    private class CustomStickySessionStorage : ILoadBalancerStickySessionStorage
    {
        public Task<StickySession> GetAsync(string key, CancellationToken cancellationToken = default)
            => Task.FromResult<StickySession>(null);

        public Task SetAsync(string key, StickySession session, TimeSpan expiration, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
