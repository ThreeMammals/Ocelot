using Microsoft.AspNetCore.Http;
using Ocelot.Configuration.File;
using Ocelot.Testing.Authentication;
using System.Net.Mime;

namespace Ocelot.Acceptance.Aggregation;

public class AggregationSteps : AuthenticationSteps
{
    protected int[] _ports = [];
    protected string[] _downstreamPaths = [];

    public override CancellationToken CancelMe => TestContext.Current.CancellationToken;

    protected int[] GivenPorts(int count)
    {
        _downstreamPaths = new string[count];
        return _ports = PortFinder.GetPorts(count);
    }

    protected FileRoute GivenAggRoute(int port, string key,
        string upstream = null, string downstream = null)
    {
        var route = GivenRoute(port, upstream, downstream);
        route.Key = key;
        return route;
    }

    public override FileConfiguration GivenConfiguration(params FileRoute[] routes)
    {
        var configuration = base.GivenConfiguration(routes);
        configuration.Aggregates.Add(new()
        {
            UpstreamPathTemplate = "/",
            UpstreamHost = "localhost",
            RouteKeys = [.. routes.Select(route => route.Key)], // [ "Laura", "Tom" ],
        });
        return configuration;
    }

    protected override Task MapStatus(HttpContext context)
    {
        int port = context.Request.Host.Port.Value;
        int index = Array.IndexOf(_ports, port);
        _downstreamPaths[index] = !string.IsNullOrEmpty(context.Request.PathBase.Value)
            ? context.Request.PathBase.Value
            : context.Request.Path.Value;
        context.Response.ContentType = MediaTypeNames.Application.Json;
        return base.MapStatus(context);
    }

    protected void ThenTheDownstreamUrlPathShouldBe(string expectedDownstreamPathOne, string expectedDownstreamPath)
    {
        _downstreamPaths[0].ShouldBe(expectedDownstreamPathOne);
        _downstreamPaths[1].ShouldBe(expectedDownstreamPath);
    }
}
