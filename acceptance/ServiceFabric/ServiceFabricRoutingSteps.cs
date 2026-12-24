using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.Configuration.File;
using Ocelot.DependencyInjection;
using Ocelot.ServiceFabric;
using System.Net.Http.Headers;

namespace Ocelot.Acceptance.ServiceFabric;

public abstract class ServiceFabricRoutingSteps : Steps
{
    public static void WithServiceFabric(IServiceCollection services)
        => services.AddOcelot().AddServiceFabric();

    private static readonly HashSet<string> HopByHopHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection",
        "Content-Length",
        "Host",
        "Keep-Alive",
        "Proxy-Connection",
        "TE",
        "Trailer",
        "Transfer-Encoding",
        "Upgrade",
    };
    private readonly Dictionary<string, int> _downstreamPorts = new(StringComparer.OrdinalIgnoreCase);
    private readonly HttpClient _proxyClient = new()
    {
        Timeout = TimeSpan.FromSeconds(5),
    };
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

    public FileConfiguration GivenServiceFabricConfiguration(params FileRoute[] routes)
    {
        var configuration = base.GivenConfiguration(routes);
        var providerPort = GivenServiceFabricReverseProxyIsRunning();
        configuration.GlobalConfiguration.ServiceDiscoveryProvider = new()
        {
            Host = "localhost",
            Port = providerPort,
            Type = ServiceFabricServiceDiscoveryProvider.Type,
        };
        return configuration;
    }

    public int GivenServiceFabricReverseProxyIsRunning()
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
            if (!HopByHopHeaders.Contains(header.Key))
            {
                request.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }
        }

        if (context.Request.ContentLength > 0)
        {
            request.Content = new StreamContent(context.Request.Body);
            foreach (var header in context.Request.Headers)
            {
                request.Content.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }
        }

        try
        {
            using var response = await _proxyClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                context.RequestAborted);
            context.Response.StatusCode = (int)response.StatusCode;
            CopyHeaders(context, response.Headers);
            CopyHeaders(context, response.Content.Headers);
            await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        }
        catch (Exception exception)
        {
            context.Response.StatusCode = StatusCodes.Status502BadGateway;
            await context.Response.WriteAsync($"{target.Uri}: {exception.Message}", context.RequestAborted);
        }
    }

    private static void CopyHeaders(HttpContext context, HttpHeaders headers)
    {
        foreach (var header in headers)
        {
            if (!HopByHopHeaders.Contains(header.Key))
            {
                context.Response.Headers.TryAdd(header.Key, new(header.Value.ToArray()));
            }
        }
    }

    private static string ServiceName(int port) => $"OcelotService{port}";
}
