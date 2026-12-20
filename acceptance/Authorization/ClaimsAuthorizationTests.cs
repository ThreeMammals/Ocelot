namespace Ocelot.Acceptance.Authorization;

public sealed class ClaimsAuthorizationTests : AuthorizationSteps
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [Trait("Feat", "1337")] // https://github.com/ThreeMammals/Ocelot/pull/1337
    [Trait("PR", "1337")] // https://github.com/ThreeMammals/Ocelot/pull/1337
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_200_OK_when_required_claim_type_is_present(string requiredValue)
    {
        var testName = TestName();
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        route.RouteClaimsRequirement = new()
        {
            { "UserType", requiredValue },
        };
        var configuration = GivenConfiguration(route);

        await GivenThereIsExternalJwtSigningService(NoScopes, CancelMe);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        GivenThereIsAServiceRunningOn(port, HttpStatusCode.OK, "Authorized");
        await GivenIHaveATokenWithClaims([new("UserType", "registered")], testName);
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Authorized");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [Trait("Bug", "1337")] // https://github.com/ThreeMammals/Ocelot/pull/1337
    [Trait("Feat", "1337")] // https://github.com/ThreeMammals/Ocelot/pull/1337
    [Trait("PR", "1337")] // https://github.com/ThreeMammals/Ocelot/pull/1337
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_403_Forbidden_when_required_claim_type_is_missing(string requiredValue)
    {
        var testName = TestName();
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        route.RouteClaimsRequirement = new()
        {
            { "UserType", requiredValue },
        };
        var configuration = GivenConfiguration(route);

        await GivenThereIsExternalJwtSigningService(NoScopes, CancelMe);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        GivenThereIsAServiceRunningOn(port, HttpStatusCode.OK, "Authorized");
        await GivenIHaveATokenWithClaims([new("OtherType", "registered")], testName);
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
        await ThenTheResponseBodyShouldBeEmpty();
    }

    [Theory]
    [InlineData("registered", HttpStatusCode.OK)]
    [InlineData("guest", HttpStatusCode.Forbidden)]
    [Trait("Commit", "b8951c4")] // https://github.com/ThreeMammals/Ocelot/commit/b8951c4
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_require_static_claim_value(string claimValue, HttpStatusCode expectedStatusCode)
    {
        var testName = TestName();
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        route.RouteClaimsRequirement = new()
        {
            { "UserType", "registered" },
        };
        var configuration = GivenConfiguration(route);

        await GivenThereIsExternalJwtSigningService(NoScopes, CancelMe);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        GivenThereIsAServiceRunningOn(port, HttpStatusCode.OK, "Authorized");
        await GivenIHaveATokenWithClaims([new("UserType", claimValue)], testName);
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheStatusCodeShouldBe(expectedStatusCode);
    }

    [Theory]
    [InlineData("14", HttpStatusCode.OK)]
    [InlineData("15", HttpStatusCode.Forbidden)]
    [Trait("Feat", "854")] // https://github.com/ThreeMammals/Ocelot/issues/854
    [Trait("PR", "855")] // https://github.com/ThreeMammals/Ocelot/pull/855
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_require_dynamic_claim_value(string claimValue, HttpStatusCode expectedStatusCode)
    {
        var testName = TestName();
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        route.UpstreamPathTemplate = "/users/{userId}";
        route.DownstreamPathTemplate = "/users/{userId}";
        route.RouteClaimsRequirement = new()
        {
            { "userid", "{userId}" },
        };
        var configuration = GivenConfiguration(route);

        await GivenThereIsExternalJwtSigningService(NoScopes, CancelMe);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        GivenThereIsAServiceRunningOn(port, HttpStatusCode.OK, "Authorized");
        await GivenIHaveATokenWithClaims([new("userid", claimValue)], testName);
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/users/14");

        ThenTheStatusCodeShouldBe(expectedStatusCode);
    }
}
