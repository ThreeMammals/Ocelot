using Microsoft.AspNetCore.Builder;
using Ocelot.Middleware;

namespace Ocelot.Acceptance.Security;

public sealed class HackingSecurityTests : Steps
{
    [Fact]
    [Trait("PR", "1221")] // https://github.com/ThreeMammals/Ocelot/pull/1221
    public async Task Should_reject_spoofed_ip_header_enumeration_when_transport_ip_is_unknown()
    {
        const string path = "/hacking";
        const string allowedIp = "192.0.2.42";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, path, "/myPath");
        route.SecurityOptions = new()
        {
            IPAllowedList = [allowedIp],
        };

        GivenThereIsAServiceRunningOn(port, route.DownstreamPathTemplate);
        GivenThereIsAConfiguration(GivenConfiguration(route));
        GivenOcelotIsRunning(WithUnknownRemoteIpAddress);

        foreach (var header in new[] { "X-Forwarded-For", "REMOTE_ADDR" })
        {
            for (var host = 0; host < 256; host++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, path);
                request.Headers.TryAddWithoutValidation(header, $"192.0.2.{host}");

                using var response = await OcelotClient.ShouldNotBeNull().SendAsync(request, CancelMe);

                response.StatusCode.ShouldBe(HttpStatusCode.Forbidden,
                    $"{header} spoofing with host {host} must not satisfy the allow list");
            }
        }
    }

    [Fact]
    [Trait("PR", "1221")] // https://github.com/ThreeMammals/Ocelot/pull/1221
    public async Task Should_allow_transport_ip_while_ignoring_spoofed_headers()
    {
        const string path = "/hacking";
        const string allowedIp = "192.0.2.42";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, path, "/myPath");
        route.SecurityOptions = new()
        {
            IPAllowedList = [allowedIp],
        };

        GivenThereIsAServiceRunningOn(port, route.DownstreamPathTemplate);
        GivenThereIsAConfiguration(GivenConfiguration(route));
        GivenOcelotIsRunning(WithAllowedRemoteIpAddress);

        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", "198.51.100.23");
        request.Headers.TryAddWithoutValidation("REMOTE_ADDR", "198.51.100.24");

        using var response = await OcelotClient.ShouldNotBeNull().SendAsync(request, CancelMe);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static void WithUnknownRemoteIpAddress(IApplicationBuilder app)
    {
        app.Use((context, next) =>
        {
            context.Connection.RemoteIpAddress = null;
            return next();
        });
        app.UseOcelot().GetAwaiter().GetResult();
    }

    private static void WithAllowedRemoteIpAddress(IApplicationBuilder app)
    {
        app.Use((context, next) =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.42");
            return next();
        });
        app.UseOcelot().GetAwaiter().GetResult();
    }
}
