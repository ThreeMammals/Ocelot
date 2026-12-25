namespace Ocelot.Acceptance.ServiceFabric;

[Trait("Feat", "2434")] // https://github.com/ThreeMammals/Ocelot/issues/2434
[Trait("PR", "2435")] // https://github.com/ThreeMammals/Ocelot/pull/2435
[Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
public sealed class ServiceFabricCaseSensitiveRoutingTests : ServiceFabricSteps
{
    [Fact]
    public async Task Should_return_response_200_when_global_ignore_case_sensitivity_set()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/products/{productId}", "/api/products/{productId}");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOnPath(port, "/api/products/1", "Some Product");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/PRODUCTS/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Should_return_response_200_when_route_ignore_case_sensitivity_set()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/products/{productId}", "/api/products/{productId}");
        route.RouteIsCaseSensitive = false;
        var configuration = GivenServiceFabricConfiguration(route);

        GivenThereIsAServiceRunningOnPath(port, "/api/products/1", "Some Product");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/PRODUCTS/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Should_return_response_404_when_route_respect_case_sensitivity_set()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/products/{productId}", "/api/products/{productId}");
        route.RouteIsCaseSensitive = true;
        var configuration = GivenServiceFabricConfiguration(route);

        GivenThereIsAServiceRunningOnPath(port, "/api/products/1", "Some Product");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/PRODUCTS/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Should_return_response_200_when_route_respect_case_sensitivity_set()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/PRODUCTS/{productId}", "/api/products/{productId}");
        route.RouteIsCaseSensitive = true;
        var configuration = GivenServiceFabricConfiguration(route);

        GivenThereIsAServiceRunningOnPath(port, "/api/products/1", "Some Product");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/PRODUCTS/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Should_return_response_404_when_global_respect_case_sensitivity_set()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/products/{productId}", "/api/products/{productId}");
        route.RouteIsCaseSensitive = true;
        var configuration = GivenServiceFabricConfiguration(route);

        GivenThereIsAServiceRunningOnPath(port, "/api/products/1", "Some Product");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/PRODUCTS/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Should_return_response_200_when_global_respect_case_sensitivity_set()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/PRODUCTS/{productId}", "/api/products/{productId}");
        route.RouteIsCaseSensitive = true;
        var configuration = GivenServiceFabricConfiguration(route);

        GivenThereIsAServiceRunningOnPath(port, "/api/products/1", "Some Product");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/PRODUCTS/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
    }
}

