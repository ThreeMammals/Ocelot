using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ocelot.Configuration.Creator;

namespace Ocelot.Security;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Forcibly adds the default <see cref="ISecurityPolicy"/> implementation to the DI container.
    /// </summary>
    /// <param name="services">The services collection to add the feature to.</param>
    /// <returns>The same <see cref="IServiceCollection"/> object.</returns>
    public static IServiceCollection AddOcelotSecurity(this IServiceCollection services)
        => services.AddOcelotSecurity<IPSecurityPolicy>();

    /// <summary>
    /// Forcibly adds a custom <see cref="ISecurityPolicy"/> implementation to the DI container.
    /// </summary>
    /// <typeparam name="TSecurityPolicy">The security policy type.</typeparam>
    /// <param name="services">The services collection to add the feature to.</param>
    /// <returns>The same <see cref="IServiceCollection"/> object.</returns>
    public static IServiceCollection AddOcelotSecurity<TSecurityPolicy>(this IServiceCollection services)
        where TSecurityPolicy : class, ISecurityPolicy
    {
        services.TryAddSingleton<ISecurityOptionsCreator, SecurityOptionsCreator>();
        return services
            .RemoveAll<ISecurityPolicy>()
            .AddSingleton<ISecurityPolicy, TSecurityPolicy>();
    }
}
