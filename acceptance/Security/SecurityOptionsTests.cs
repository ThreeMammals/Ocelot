using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides; // !!!
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ocelot.Configuration.File;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Ocelot.Security;

namespace Ocelot.Acceptance.Security;

public sealed class SecurityOptionsTests : Steps
{
    [Fact]
    [Trait("Feat", "2170")] // https://github.com/ThreeMammals/Ocelot/pull/2170
    public async Task Should_call_with_allowed_ip_in_global_config()
    {
        var ip = "192.168.1.35";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/worldPath", "/myPath");
        GivenRouteForwardingClientIpAddressViaHeader(route, ForwardedHeadersDefaults.XForwardedForHeaderName);
        var configuration = GivenGlobalConfiguration(route, "192.168.1.30-50", "192.168.1.1-100");

        GivenThereIsAServiceRunningOn(port, route.DownstreamPathTemplate, EchoHeaders);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithUseForwardedHeaders);
        GivenIAddAHeader(ForwardedHeadersDefaults.XForwardedForHeaderName, ip);
        await WhenIGetUrlOnTheApiGateway("/worldPath");

        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Fabrizio");
        ThenTheResponseHeaderIs(ForwardedHeadersDefaults.XForwardedForHeaderName, ip);
    }

    [Fact]
    [Trait("Feat", "2170")] // https://github.com/ThreeMammals/Ocelot/pull/2170
    public async Task Should_block_call_with_blocked_ip_in_global_config()
    {
        var ip = "192.168.1.55";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/worldPath", "/myPath");
        GivenRouteForwardingClientIpAddressViaHeader(route, ForwardedHeadersDefaults.XForwardedForHeaderName);
        var configuration = GivenGlobalConfiguration(route, "192.168.1.30-50", "192.168.1.1-100");

        GivenThereIsAServiceRunningOn(port, route.DownstreamPathTemplate, EchoHeaders);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithUseForwardedHeaders);
        GivenIAddAHeader(ForwardedHeadersDefaults.XForwardedForHeaderName, ip);
        await WhenIGetUrlOnTheApiGateway("/worldPath");

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
        await ThenTheResponseBodyShouldBeEmpty();
        ThenTheResponseHeaderExists(ForwardedHeadersDefaults.XForwardedForHeaderName, false);
    }

    [Fact]
    public async Task Should_call_with_allowed_ip_in_route_config()
    {
        var ip = "192.168.1.1";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/worldPath", "/myPath");
        GivenRouteForwardingClientIpAddressViaHeader(route, ForwardedHeadersDefaults.XForwardedForHeaderName);
        route.SecurityOptions = new()
        {
            IPAllowedList = [ip],
        };
        var configuration = GivenConfiguration(route);

        GivenThereIsAServiceRunningOn(port, route.DownstreamPathTemplate, EchoHeaders);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithUseForwardedHeaders);
        GivenIAddAHeader(ForwardedHeadersDefaults.XForwardedForHeaderName, ip);
        await WhenIGetUrlOnTheApiGateway("/worldPath");

        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Fabrizio");
        ThenTheResponseHeaderIs(ForwardedHeadersDefaults.XForwardedForHeaderName, ip);
    }

    [Fact]
    public async Task Should_block_call_with_blocked_ip_in_route_config()
    {
        var ip = "192.168.1.1";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/worldPath", "/myPath");
        GivenRouteForwardingClientIpAddressViaHeader(route, ForwardedHeadersDefaults.XForwardedForHeaderName);
        route.SecurityOptions = new()
        {
            IPBlockedList = [ip],
        };
        var configuration = GivenConfiguration(route);

        GivenThereIsAServiceRunningOn(port, route.DownstreamPathTemplate, EchoHeaders);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithUseForwardedHeaders);
        GivenIAddAHeader(ForwardedHeadersDefaults.XForwardedForHeaderName, ip);
        await WhenIGetUrlOnTheApiGateway("/worldPath");

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
        await ThenTheResponseBodyShouldBeEmpty();
    }

    [Fact]
    [Trait("Feat", "2170")] // https://github.com/ThreeMammals/Ocelot/pull/2170
    public async Task Should_call_with_allowed_ip_in_route_config_and_blocked_ip_in_global_config()
    {
        var ip = "192.168.1.55";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/worldPath", "/myPath");
        GivenRouteForwardingClientIpAddressViaHeader(route, ForwardedHeadersDefaults.XForwardedForHeaderName);
        route.SecurityOptions = new()
        {
            IPAllowedList = [ip],
        };
        var configuration = GivenGlobalConfiguration(route, "192.168.1.30-50", "192.168.1.1-100");

        GivenThereIsAServiceRunningOn(port, route.DownstreamPathTemplate, EchoHeaders);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithUseForwardedHeaders);
        GivenIAddAHeader(ForwardedHeadersDefaults.XForwardedForHeaderName, ip);
        await WhenIGetUrlOnTheApiGateway("/worldPath");

        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Fabrizio");
        ThenTheResponseHeaderIs(ForwardedHeadersDefaults.XForwardedForHeaderName, ip);
    }

    [Fact]
    [Trait("Feat", "2170")] // https://github.com/ThreeMammals/Ocelot/pull/2170
    public async Task Should_block_call_with_blocked_ip_in_route_config_and_allowed_ip_in_global_config()
    {
        var ip = "192.168.1.35";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/worldPath", "/myPath");
        GivenRouteForwardingClientIpAddressViaHeader(route, ForwardedHeadersDefaults.XForwardedForHeaderName);
        route.SecurityOptions = new()
        {
            IPBlockedList = [ip],
        };
        var configuration = GivenGlobalConfiguration(route, "192.168.1.30-50", "192.168.1.1-100");

        GivenThereIsAServiceRunningOn(port, route.DownstreamPathTemplate, EchoHeaders);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithUseForwardedHeaders);
        GivenIAddAHeader(ForwardedHeadersDefaults.XForwardedForHeaderName, ip);
        await WhenIGetUrlOnTheApiGateway("/worldPath");

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
        await ThenTheResponseBodyShouldBeEmpty();
    }

    private static void GivenRouteForwardingClientIpAddressViaHeader(FileRoute r, string header)
        => r.UpstreamHeaderTransform.Add(header, "{RemoteIpAddress}"); // forward the header to downstream

    private static Task EchoHeaders(HttpContext context)
    {
        foreach (var h in context.Request.Headers)
            context.Response.Headers.Add(h);
        context.Response.StatusCode = (int)HttpStatusCode.OK;
        return context.Response.WriteAsync("Hello from Fabrizio");
    }

    private FileConfiguration GivenGlobalConfiguration(FileRoute route, string allowed, string blocked, bool exclude = true)
    {
        var config = GivenConfiguration(route);
        config.GlobalConfiguration.SecurityOptions = new()
        {
            IPAllowedList = new() { allowed },
            IPBlockedList = new() { blocked },
            ExcludeAllowedFromBlocked = exclude,
        };
        return config;
    }

    private static void WithUseForwardedHeaders(IApplicationBuilder app)
    {
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
        });
        app.UseOcelot().GetAwaiter().GetResult();
    }

    [Fact]
    [Trait("PR", "1221")] // https://github.com/ThreeMammals/Ocelot/pull/1221
    public async Task Should_use_custom_Forwarded_header_ip()
    {
        var ip = "192.0.2.60";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/worldPath", "/myPath");
        route.SecurityOptions = new()
        {
            IPAllowedList = [ip],
        };

        GivenThereIsAServiceRunningOn(port, route.DownstreamPathTemplate);
        GivenThereIsAConfiguration(GivenConfiguration(route));
        GivenOcelotIsRunning(WithForwardedIPSecurityPolicy);
        GivenIAddAHeader("Forwarded", $"for={ip};proto=http;by=203.0.113.43");
        await WhenIGetUrlOnTheApiGateway("/worldPath");

        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("PR", "1221")] // https://github.com/ThreeMammals/Ocelot/pull/1221
    public async Task Should_use_custom_XRealIp_header_ip()
    {
        var ip = "198.51.100.23";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/worldPath", "/myPath");
        route.SecurityOptions = new()
        {
            IPAllowedList = [ip],
        };

        GivenThereIsAServiceRunningOn(port, route.DownstreamPathTemplate);
        GivenThereIsAConfiguration(GivenConfiguration(route));
        GivenOcelotIsRunning(WithXRealIPSecurityPolicy);
        GivenIAddAHeader("X-Real-IP", ip);
        await WhenIGetUrlOnTheApiGateway("/worldPath");

        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
    }

    private static void WithForwardedIPSecurityPolicy(IServiceCollection services)
    {
        services.AddOcelot();
        services.RemoveAll<ISecurityPolicy>();
        services.AddSingleton<ISecurityPolicy, ForwardedIPSecurityPolicy>();
    }

    private static void WithXRealIPSecurityPolicy(IServiceCollection services)
    {
        services.AddOcelot();
        services.RemoveAll<ISecurityPolicy>();
        services.AddSingleton<ISecurityPolicy, XRealIPSecurityPolicy>();
    }
}

internal abstract class HeaderIPSecurityPolicy(IHttpContextAccessor contextAccessor) : IPSecurityPolicy(contextAccessor)
{
    protected HttpContext GetContext(HttpContext context) => context ?? contextAccessor.HttpContext;

    protected override IPAddress ClientIpAddress(out string clientIp, HttpContext context = null)
    {
        clientIp = GetClientIpAddress(context, useRemoteIpAddress: false);
        return IPAddress.TryParse(clientIp, out var address) ? address : null;
    }
}

internal sealed class ForwardedIPSecurityPolicy(IHttpContextAccessor contextAccessor) : HeaderIPSecurityPolicy(contextAccessor)
{
    protected override string XForwardedFor(HttpContext context = null)
    {
        var ip = base.XForwardedFor(context);
        if (!string.IsNullOrWhiteSpace(ip))
            return ip;

        context = GetContext(context);
        if (context == null)
            return ip;

        foreach (var element in context.Request.Headers["Forwarded"].ToString().Split(','))
        {
            var parameter = element.Split(';')
                .Select(p => p.Trim())
                .FirstOrDefault(p => p.StartsWith("for=", StringComparison.OrdinalIgnoreCase));
            if (parameter == null)
                continue;

            var identifier = parameter[(parameter.IndexOf('=') + 1)..].Trim().Trim('"');
            if (IPAddress.TryParse(identifier, out var address))
                return address.ToString();
            if (identifier.StartsWith('[') && identifier.IndexOf(']') is var closingBracket && closingBracket > 0)
                return identifier[1..closingBracket];

            var portSeparator = identifier.LastIndexOf(':');
            if (portSeparator > 0 && IPAddress.TryParse(identifier[..portSeparator], out address))
                return address.ToString();

            return identifier;
        }

        return ip;
    }
}

internal sealed class XRealIPSecurityPolicy(IHttpContextAccessor contextAccessor) : HeaderIPSecurityPolicy(contextAccessor)
{
    protected override string CustomHeaders(HttpContext context = null)
    {
        var ip = base.CustomHeaders(context);
        if (!string.IsNullOrWhiteSpace(ip))
            return ip;

        context = GetContext(context);
        if (context == null)
            return ip;

        var realIp = context.Request.Headers["X-Real-IP"].ToString().Trim();
        return IPAddress.TryParse(realIp, out var address) ? address.ToString() : realIp;
    }
}
