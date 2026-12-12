using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ocelot.Security;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Forcibly adds a custom <see cref="ISecurityPolicy"/> implementation to the DI container.
    /// </summary>
    /// <typeparam name="TSecurityPolicy">The security policy type.</typeparam>
    /// <param name="services">The services collection to add the feature to.</param>
    /// <returns>The same <see cref="IServiceCollection"/> object.</returns>
    public static IServiceCollection AddOcelotSecurity<TSecurityPolicy>(this IServiceCollection services)
        where TSecurityPolicy : class, ISecurityPolicy
        => services
            .RemoveAll<ISecurityPolicy>()
            .AddSingleton<ISecurityPolicy, TSecurityPolicy>();
}
