using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Infrastructure.Extensions;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.Values;

namespace Ocelot.DownstreamUrlCreator;

public class DownstreamUrlCreatorMiddleware : OcelotMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IDownstreamPathPlaceholderReplacer _placeholderReplacer;
    private readonly IDownstreamPathFormatter _pathFormatter;

    protected const char Slash = '/';

    public DownstreamUrlCreatorMiddleware(RequestDelegate next,
        IOcelotLoggerFactory loggerFactory,
        IDownstreamPathPlaceholderReplacer placeholderReplacer,
        IDownstreamPathFormatter pathFormatter)
        : base(loggerFactory.CreateLogger<DownstreamUrlCreatorMiddleware>())
    {
        _next = next;
        _placeholderReplacer = placeholderReplacer;
        _pathFormatter = pathFormatter;
    }

    public async Task Invoke(HttpContext context)
    {
        var route = context.Items.Route();
        var downstreamRoute = context.Items.DownstreamRoute();
        var downstreamPathTemplate = route?.DownstreamPathTemplate ?? downstreamRoute.DownstreamPathTemplate; // TODO See MultiplexingMiddleware.ProcessRouteAsync
        var pathTemplate = downstreamPathTemplate.Value;
        var placeholders = context.Items.TemplatePlaceholderNameAndValues();
        var downstreamPath = _placeholderReplacer.Replace(pathTemplate, placeholders);
        if (downstreamPath.Value.IsEmpty())
        {
            throw new NotSupportedException($"{_placeholderReplacer.GetType().Name} returned an empty {nameof(DownstreamPath)} for the route {downstreamRoute.Name()}.");
        }

        var dsPath = downstreamPath.Value;
        var downstreamRequest = context.Items.DownstreamRequest();
        var upstreamPath = downstreamRequest.AbsolutePath;
        if (dsPath.EndsWith(Slash) && !upstreamPath.EndsWith(Slash))
        {
            dsPath = dsPath.TrimEnd(Slash);
            downstreamPath = new DownstreamPath(dsPath);
        }

        if (!string.IsNullOrEmpty(downstreamRoute.DownstreamScheme))
        {
            // TODO Make sure this works, hopefully there is a test ;E
            context.Items.DownstreamRequest().Scheme = downstreamRoute.DownstreamScheme;
        }

        var internalConfiguration = context.Items.IInternalConfiguration();

        _pathFormatter.Format(downstreamRequest, downstreamRoute, internalConfiguration, placeholders, downstreamPath);

        Logger.LogDebug(() => $"Downstream URL: {downstreamRequest}");

        await _next.Invoke(context);
    }

}
