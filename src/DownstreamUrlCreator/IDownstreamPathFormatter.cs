using Ocelot.Configuration;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Request.Middleware;
using Ocelot.Values;

namespace Ocelot.DownstreamUrlCreator;

public interface IDownstreamPathFormatter
{
    DownstreamPath Replace(
        string downstreamPathTemplate,
        IReadOnlyList<PlaceholderNameAndValue> placeholders);

    void Format(
        DownstreamRequest downstreamRequest,
        DownstreamRoute downstreamRoute,
        IInternalConfiguration configuration,
        IReadOnlyList<PlaceholderNameAndValue> placeholders,
        DownstreamPath downstreamPath);
}
