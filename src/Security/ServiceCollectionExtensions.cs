using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ocelot.Security;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Forcibly adds a custom <see cref="ISecurityPolicy"/> implementation to the DI container.
    /// </summary>
    /// <typeparam name="TPolicy">The security policy type.</typeparam>
    /// <param name="services">The services collection to add the feature to.</param>
    /// <param name="forcedReplacement">The flag indicating forced replacement of the service.</param>
    /// <returns>The same <see cref="IServiceCollection"/> object.</returns>
    public static IServiceCollection AddOcelotSecurity<TPolicy>(this IServiceCollection services, bool forcedReplacement = true)
        where TPolicy : class, ISecurityPolicy
    {
        if (forcedReplacement) services.RemoveAll<ISecurityPolicy>();
        return services.AddSingleton<ISecurityPolicy, TPolicy>();
    }
}
