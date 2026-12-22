using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ocelot.LoadBalancer.Interfaces;

namespace Ocelot.LoadBalancer;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Forcefully replaces the load balancer sticky-session storage registration.
    /// </summary>
    /// <typeparam name="TStorage">The sticky-session storage implementation type.</typeparam>
    /// <param name="services">The services collection to add the storage to.</param>
    /// <returns>The same <see cref="IServiceCollection"/> object.</returns>
    public static IServiceCollection AddOcelotLoadBalancerStickySessionStorage<TStorage>(this IServiceCollection services)
        where TStorage : class, ILoadBalancerStickySessionStorage
        => services.RemoveAll<ILoadBalancerStickySessionStorage>()
            .AddSingleton<ILoadBalancerStickySessionStorage, TStorage>();

    /// <summary>
    /// Short alias for <see cref="AddOcelotLoadBalancerStickySessionStorage{TStorage}"/>.
    /// </summary>
    /// <typeparam name="TStorage">The sticky-session storage implementation type.</typeparam>
    /// <param name="services">The services collection to add the storage to.</param>
    /// <returns>The same <see cref="IServiceCollection"/> object.</returns>
    public static IServiceCollection AddOcelotStickySessionStorage<TStorage>(this IServiceCollection services)
        where TStorage : class, ILoadBalancerStickySessionStorage
        => services.AddOcelotLoadBalancerStickySessionStorage<TStorage>();
}
