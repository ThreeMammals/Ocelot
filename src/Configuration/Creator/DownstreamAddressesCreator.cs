using Ocelot.Configuration.File;
using Ocelot.Infrastructure;
using Ocelot.Infrastructure.Extensions;
using Ocelot.Logging;

namespace Ocelot.Configuration.Creator;

public class DownstreamAddressesCreator : IDownstreamAddressesCreator
{
    private static readonly char[] Braces = [Placeholders.OpeningBrace, Placeholders.ClosingBrace];
    private readonly IOcelotLogger _logger;

    public DownstreamAddressesCreator() { }

    public DownstreamAddressesCreator(IOcelotLoggerFactory loggerFactory)
    {
        _logger = loggerFactory.CreateLogger<DownstreamAddressesCreator>();
    }

    public List<DownstreamHostAndPort> Create(FileRoute route)
    {
        return route.DownstreamHostAndPorts.Select(hostAndPort => new DownstreamHostAndPort(hostAndPort.Host, hostAndPort.Port)).ToList();
    }

    public List<DownstreamHostAndPort> Create(FileRoute route, FileGlobalConfiguration globalConfiguration)
        => route.DownstreamHostAndPorts.Select(host => Create(route, host, globalConfiguration)).ToList();

    /// <summary>Creates a downstream address from the host of the route, which is either a real host or a reference to an alias declared in the <see cref="FileGlobalConfiguration.DownstreamHosts"/> global option.</summary>
    /// <remarks>A host which cannot be resolved is never dropped: it is used as written.</remarks>
    /// <param name="route">The route object.</param>
    /// <param name="host">The host of the route.</param>
    /// <param name="globalConfiguration">The global configuration with declared aliases.</param>
    /// <returns>A <see cref="DownstreamHostAndPort"/> object.</returns>
    protected virtual DownstreamHostAndPort Create(FileRoute route, FileHostAndPort host, FileGlobalConfiguration globalConfiguration)
    {
        var useServiceDiscovery = !route.ServiceName.IsEmpty(); // the hosts of the route are not used then
        if (!TryGetAlias(host.Host, out var alias))
        {
            if (!useServiceDiscovery && host.Host?.IndexOfAny(Braces) >= 0)
            {
                _logger?.LogWarning(() => $"Route '{route}': downstream host '{host.Host}' contains braces but is not an alias reference, so it is used as written. An alias must be the whole {nameof(FileHostAndPort.Host)} value, for example '{{ServiceA}}'.");
            }

            return new(host.Host, host.Port);
        }

        if (!TryFindHost(globalConfiguration, alias, out var target) || target is null)
        {
            if (!useServiceDiscovery)
            {
                _logger?.LogWarning(() => $"Route '{route}': downstream host alias '{host.Host}' is not defined in {nameof(FileConfiguration.GlobalConfiguration)}.{nameof(FileGlobalConfiguration.DownstreamHosts)}, so the host is used as written and requests to this route will fail.");
            }

            return new(host.Host, host.Port);
        }

        var port = host.Port > 0 ? host.Port : target.Port; // the port of the route wins
        _logger?.LogDebug(() => $"Route '{route}': downstream host alias '{host.Host}' resolved to '{target.Host}:{port}'.");
        return new(target.Host, port);
    }

    /// <summary>Checks whether the host is a reference to an alias, which is the whole host value in braces, for example <c>{ServiceA}</c>.</summary>
    /// <param name="host">The host value to check.</param>
    /// <param name="alias">The name of the alias without braces, which can be empty; or <see langword="null"/> if the host is not an alias reference.</param>
    /// <returns><see langword="true"/> if the host is an alias reference; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetAlias(string host, out string alias)
    {
        alias = null;
        if (host is null || host.Length < 2 || host[0] != Placeholders.OpeningBrace || host[^1] != Placeholders.ClosingBrace)
        {
            return false;
        }

        var name = host[1..^1];
        if (name.IndexOfAny(Braces) >= 0)
        {
            return false;
        }

        alias = name;
        return true;
    }

    /// <summary>Finds the alias in the <see cref="FileGlobalConfiguration.DownstreamHosts"/> global option, ignoring the case of its name.</summary>
    /// <param name="globalConfiguration">The global configuration with declared aliases.</param>
    /// <param name="alias">The name of the alias without braces.</param>
    /// <param name="host">The definition of the alias, which is <see langword="null"/> if the alias is declared without a definition.</param>
    /// <returns><see langword="true"/> if the alias is declared; otherwise, <see langword="false"/>.</returns>
    public static bool TryFindHost(FileGlobalConfiguration globalConfiguration, string alias, out FileHostAndPort host)
    {
        host = null;
        var hosts = globalConfiguration?.DownstreamHosts;
        if (hosts is null || alias is null)
        {
            return false;
        }

        foreach (var declared in hosts)
        {
            if (alias.Equals(declared.Key, StringComparison.OrdinalIgnoreCase))
            {
                host = declared.Value;
                return true;
            }
        }

        return false;
    }
}
