using Microsoft.AspNetCore.Http;

namespace Ocelot.Acceptance.ServiceFabric;

/// <summary>
/// Feature: <see href="https://ocelot.readthedocs.io/en/latest/features/routing.html#upstream-host">Upstream Host</see>,
/// with docs: <see href="https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst#upstream-host-4">Upstream Host</see>.
/// </summary>
[Trait("Feat", "2434")] // https://github.com/ThreeMammals/Ocelot/issues/2434
[Trait("PR", "2435")] // https://github.com/ThreeMammals/Ocelot/pull/2435
[Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
public sealed class ServiceFabricUpstreamHostTests : ServiceFabricSteps
{
    [Fact]
    public async Task Should_return_response_200_with_simple_url_and_hosts_match()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenDefaultRoute(port).WithUpstreamHost("localhost");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_200_with_simple_url_and_hosts_match_multiple_re_routes()
    {
        var port = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route = GivenDefaultRoute(port).WithUpstreamHost("localhost");
        var route2 = GivenDefaultRoute(port2).WithUpstreamHost("DONTMATCH");
        var configuration = GivenServiceFabricConfiguration(route, route2);
        GivenThereIsAServiceRunningOn(port, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_200_with_simple_url_and_hosts_match_multiple_re_routes_reversed()
    {
        var port = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route = GivenDefaultRoute(port).WithUpstreamHost("DONTMATCH");
        var route2 = GivenDefaultRoute(port2).WithUpstreamHost("localhost");
        var configuration = GivenServiceFabricConfiguration(route, route2);
        GivenThereIsAServiceRunningOn(port2, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_200_with_simple_url_and_hosts_match_multiple_re_routes_reversed_with_no_host_first()
    {
        var port = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route = GivenDefaultRoute(port).WithUpstreamHost(null);
        var route2 = GivenDefaultRoute(port2).WithUpstreamHost("localhost");
        var configuration = GivenServiceFabricConfiguration(route, route2);
        GivenThereIsAServiceRunningOn(port2, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_404_with_simple_url_and_hosts_dont_match()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenDefaultRoute(port).WithUpstreamHost("127.0.0.20:5000");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    private void GivenThereIsAServiceRunningOn(int port, string basePath, HttpStatusCode statusCode, string responseBody)
    {
        handler.GivenThereIsAServiceRunningOn(port, basePath, context =>
        {
            var downstreamPath = !string.IsNullOrEmpty(context.Request.PathBase.Value) ? context.Request.PathBase.Value : context.Request.Path.Value;
            bool oK = downstreamPath == basePath;
            context.Response.StatusCode = oK ? (int)statusCode : (int)HttpStatusCode.NotFound;
            return context.Response.WriteAsync(oK ? responseBody : "downstream path didn't match base path");
        });
    }
}

