using System;
using System.Collections.Generic;
using Ocelot.Configuration;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.DownstreamUrlCreator;
using Ocelot.Request.Middleware;
using Ocelot.Values;

namespace Ocelot.ServiceFabric;

public sealed class ServiceFabricDownstreamPathFormatter : DefaultDownstreamPathFormatter
{
    private readonly IDownstreamPathPlaceholderReplacer _replacer;

    public ServiceFabricDownstreamPathFormatter(IDownstreamPathPlaceholderReplacer replacer)
    {
        _replacer = replacer;
    }

    public override bool TryFormat(
        DownstreamRequest downstreamRequest,
        DownstreamRoute downstreamRoute,
        IInternalConfiguration configuration,
        IReadOnlyList<PlaceholderNameAndValue> placeholders,
        DownstreamPath downstreamPath)
    {
        base.TryFormat(downstreamRequest, downstreamRoute, configuration, placeholders, downstreamPath);

        if (!ServiceFabricServiceDiscoveryProvider.Type.Equals(configuration.ServiceProviderConfiguration.Type, StringComparison.OrdinalIgnoreCase)
            || !downstreamRoute.UseServiceDiscovery)
        {
            return true;
        }

        var serviceName = _replacer.Replace(downstreamRoute.ServiceName, placeholders);
        downstreamRequest.AbsolutePath = $"/{serviceName.Value}{downstreamRequest.AbsolutePath}";
        return true;
    }
}
