using Ocelot.Configuration;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Request.Middleware;
using Ocelot.Values;

namespace Ocelot.DownstreamUrlCreator;

/// <summary>Replaces downstream path placeholders and formats the final downstream path and query string.</summary>
public interface IDownstreamPathFormatter
{
    /// <summary>Replaces placeholders in a downstream path template.</summary>
    /// <param name="downstreamPathTemplate">The downstream path template.</param>
    /// <param name="placeholders">Placeholder names and values from route matching.</param>
    /// <returns>The downstream path with placeholders replaced.</returns>
    DownstreamPath Replace(
        string downstreamPathTemplate,
        IReadOnlyList<PlaceholderNameAndValue> placeholders);

    /// <summary>Formats the downstream request path and query string.</summary>
    /// <param name="downstreamRequest">The request whose URL is being formatted.</param>
    /// <param name="downstreamRoute">The selected downstream route.</param>
    /// <param name="configuration">The effective internal Ocelot configuration.</param>
    /// <param name="placeholders">Placeholder names and values from route matching.</param>
    /// <param name="downstreamPath">The downstream path template after initial placeholder replacement.</param>
    void Format(
        DownstreamRequest downstreamRequest,
        DownstreamRoute downstreamRoute,
        IInternalConfiguration configuration,
        IReadOnlyList<PlaceholderNameAndValue> placeholders,
        DownstreamPath downstreamPath);
}
