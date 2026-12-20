namespace Ocelot.Acceptance.Authorization;

public sealed class ClaimsAuthorizationTests : AuthorizationSteps
{
    [Theory]
    [Trait("PR", "1337")] // https://github.com/ThreeMammals/Ocelot/pull/1337
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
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
    [Trait("PR", "1337")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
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
    [Trait("PR", "1337")]
    [InlineData("registered", HttpStatusCode.OK)]
    [InlineData("guest", HttpStatusCode.Forbidden)]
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
    [Trait("PR", "1337")]
    [InlineData("14", HttpStatusCode.OK)]
    [InlineData("15", HttpStatusCode.Forbidden)]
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
