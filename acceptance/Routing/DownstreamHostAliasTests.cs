namespace Ocelot.Acceptance.Routing;

[Trait("Feat", "692")] // https://github.com/ThreeMammals/Ocelot/issues/692
public sealed class DownstreamHostAliasTests : Steps
{
    [Theory]
    [InlineData("{ServiceA}")]
    [InlineData("{servicea}")] // the name of the alias is not case-sensitive
    public async Task Should_route_to_host_and_port_of_alias(string host)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port);
        route.DownstreamHostAndPorts = [new(host, 0)];
        var configuration = GivenConfiguration(route);
        configuration.GlobalConfiguration.DownstreamHosts.Add("ServiceA", Localhost(port));
        GivenThereIsAServiceRunningOn(port, "Hello from ServiceA");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from ServiceA");
    }

    [Fact]
    public async Task Should_route_to_port_of_route_when_route_overrides_port_of_alias()
    {
        var aliasPort = PortFinder.GetRandomPort();
        var routePort = PortFinder.GetRandomPort();
        var route = GivenRoute(routePort);
        route.DownstreamHostAndPorts = [new("{ServiceA}", routePort)];
        var configuration = GivenConfiguration(route);
        configuration.GlobalConfiguration.DownstreamHosts.Add("ServiceA", Localhost(aliasPort));
        GivenThereIsAServiceRunningOn(aliasPort, "Hello from port of alias");
        GivenThereIsAServiceRunningOn(routePort, "Hello from port of route");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from port of route");
    }

    [Fact]
    public async Task Should_start_and_route_when_host_in_braces_is_used_but_no_aliases_are_defined()
    {
        // A configuration without aliases is validated as before they were introduced
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/laura", "/");
        var routeWithBraces = GivenRoute(port, "/braces", "/");
        routeWithBraces.DownstreamHostAndPorts = [new("{ServiceA}", port)];
        var configuration = GivenConfiguration(route, routeWithBraces);
        GivenThereIsAServiceRunningOn(port, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway("/laura");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }
}
