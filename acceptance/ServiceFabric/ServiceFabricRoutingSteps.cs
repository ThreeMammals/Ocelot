using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.Configuration.File;
using Ocelot.DependencyInjection;
using Ocelot.ServiceFabric;
using System.Net.Http.Headers;

namespace Ocelot.Acceptance.ServiceFabric;

public abstract class ServiceFabricRoutingSteps : Steps
{
    private readonly Dictionary<string, int> _downstreamPorts = new(StringComparer.OrdinalIgnoreCase);
    private readonly HttpClient _proxyClient = new();
    private int _proxyPort;

    public override FileRoute GivenRoute(int port, string upstream = null, string downstream = null)
    {
        var route = base.GivenRoute(port, upstream, downstream);
        route.ServiceName = ServiceName(port);
        _downstreamPorts[route.ServiceName] = port;
        return route;
    }

    public override FileRoute GivenRouteWithMethods(int port, params string[] methods)
    {
        var route = base.GivenRouteWithMethods(port, methods);
        route.ServiceName = ServiceName(port);
        _downstreamPorts[route.ServiceName] = port;
        return route;
    }

    public override FileConfiguration GivenConfiguration(params FileRoute[] routes)
    {
        var configuration = base.GivenConfiguration(routes);
        var servicePorts = routes
            .Select(route => _downstreamPorts[route.ServiceName])
            .Distinct()
            .ToArray();
        var providerPort = servicePorts.Length == 1
            ? servicePorts[0]
            : StartReverseProxy();
        configuration.GlobalConfiguration.ServiceDiscoveryProvider = new()
        {
            Host = "localhost",
            Port = providerPort,
            Type = ServiceFabricServiceDiscoveryProvider.Type,
        };
        return configuration;
    }

    public override void GivenThereIsAServiceRunningOnPath(
        int port,
        string basePath,
        string responseBody = "")
        => base.GivenThereIsAServiceRunningOnPath(
            port,
            $"/{ServiceName(port)}{basePath}",
            responseBody);

    public new int GivenOcelotIsRunning()
        => base.GivenOcelotIsRunning(services => services
            .AddOcelot()
            .AddServiceFabric());

    private int StartReverseProxy()
    {
        if (_proxyPort != 0)
        {
            return _proxyPort;
        }

        _proxyPort = PortFinder.GetRandomPort();
        handler.GivenThereIsAServiceRunningOn(_proxyPort, ForwardToService);
        return _proxyPort;
    }

    private async Task ForwardToService(HttpContext context)
    {
        var match = _downstreamPorts
            .OrderByDescending(pair => pair.Key.Length)
            .FirstOrDefault(pair => context.Request.Path.StartsWithSegments(
                $"/{pair.Key}",
                out PathString remaining));

        if (match.Key is null)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var prefix = $"/{match.Key}";
        var requestPath = context.Request.Path.Value[prefix.Length..];
        var target = new UriBuilder(
            Uri.UriSchemeHttp,
            "localhost",
            match.Value,
            requestPath,
            context.Request.QueryString.Value);
        using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), target.Uri);

        foreach (var header in context.Request.Headers)
        {
            if (!header.Key.Equals("Host", StringComparison.OrdinalIgnoreCase))
            {
                request.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }
        }

        if (context.Request.ContentLength > 0 ||
            context.Request.Headers.TransferEncoding.Count > 0)
        {
            request.Content = new StreamContent(context.Request.Body);
            foreach (var header in context.Request.Headers)
            {
                request.Content.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }
        }

        using var response = await _proxyClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            context.RequestAborted);
        context.Response.StatusCode = (int)response.StatusCode;
        CopyHeaders(context, response.Headers);
        CopyHeaders(context, response.Content.Headers);
        await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
    }

    private static void CopyHeaders(HttpContext context, HttpHeaders headers)
    {
        foreach (var header in headers)
        {
            context.Response.Headers.TryAdd(header.Key, new(header.Value.ToArray()));
        }
    }

    private static string ServiceName(int port) => $"OcelotService{port}";
}
