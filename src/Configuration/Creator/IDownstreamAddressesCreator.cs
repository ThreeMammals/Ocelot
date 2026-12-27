using Ocelot.Configuration.File;

namespace Ocelot.Configuration.Creator;

public interface IDownstreamAddressesCreator
{
    List<DownstreamHostAndPort> Create(FileRoute route);

    /// <summary>
    /// Creates downstream addresses of the route, resolving the aliases defined in the <see cref="FileGlobalConfiguration.DownstreamHosts"/> global option.
    /// </summary>
    /// <remarks>By default, the <paramref name="globalConfiguration"/> is ignored and the addresses are created by the <see cref="Create(FileRoute)"/> method.</remarks>
    /// <param name="route">The route object.</param>
    /// <param name="globalConfiguration">The global configuration with defined aliases.</param>
    /// <returns>A <see cref="List{T}"/> collection, where T is <see cref="DownstreamHostAndPort"/>.</returns>
    List<DownstreamHostAndPort> Create(FileRoute route, FileGlobalConfiguration globalConfiguration) => Create(route);
}
