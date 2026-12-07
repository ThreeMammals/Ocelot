using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ocelot.Configuration.Repository;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Forcibly adds a custom <see cref="IFileConfigurationRepository"/> implementation to the DI container.
    /// </summary>
    /// <typeparam name="TRepository">The configuration repository type.</typeparam>
    /// <param name="services">The services collection to add the feature to.</param>
    /// <returns>The same <see cref="IServiceCollection"/> object.</returns>
    public static IServiceCollection AddOcelotFileConfigurationRepository<TRepository>(this IServiceCollection services)
        where TRepository : class, IFileConfigurationRepository
        => services.RemoveAll<IFileConfigurationRepository>().AddSingleton<IFileConfigurationRepository, TRepository>();

    /// <summary>
    /// Forcibly adds a custom <see cref="IFileConfigurationRepository"/> implementation to the DI container with the specified constructor parameters.
    /// </summary>
    /// <typeparam name="TRepository">The configuration repository type.</typeparam>
    /// <param name="services">The services collection to add the feature to.</param>
    /// <param name="parameters">The constructor parameters for the repository.</param>
    /// <returns>The same <see cref="IServiceCollection"/> object.</returns>
    public static IServiceCollection AddOcelotFileConfigurationRepository<TRepository>(this IServiceCollection services, params object[] parameters)
        where TRepository : class, IFileConfigurationRepository
        => services.RemoveAll<IFileConfigurationRepository>()
            .AddSingleton<IFileConfigurationRepository>(provider => ActivatorUtilities.CreateInstance<TRepository>(provider, parameters));
}
