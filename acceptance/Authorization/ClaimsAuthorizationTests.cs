using Microsoft.Extensions.DependencyInjection;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Infrastructure.Claims;
using Ocelot.Responses;
using System.Security.Claims;

namespace Ocelot.Acceptance.Authorization;

public sealed class ClaimsAuthorizationTests : AuthorizationSteps
{
    [Fact]
    [Trait("Commit", "3285be3")] // https://github.com/ThreeMammals/Ocelot/commit/3285be3c735d7e8f3adfd49ae3722040cba73952
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_403_Forbidden_when_claims_parser_returns_error()
    {
        var parser = new Mock<IClaimsParser>();
        parser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), It.IsAny<string>()))
            .Returns(new ErrorResponse<List<string>>(new CannotFindClaimError("Unable to read claims")));

        await WhenClaimsAreAuthorized(
            claims: [new("UserType", "registered")],
            requirement: new() { { "UserType", "registered" } },
            configureServices: services => services.AddSingleton(parser.Object));

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
        await ThenTheResponseBodyShouldBeEmpty();
    }

    [Fact]
    [Trait("Commit", "3285be3")] // https://github.com/ThreeMammals/Ocelot/commit/3285be3c735d7e8f3adfd49ae3722040cba73952
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_403_Forbidden_when_claims_parser_returns_null_values()
    {
        var parser = new Mock<IClaimsParser>();
        parser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), It.IsAny<string>()))
            .Returns(new OkResponse<List<string>>(null));

        await WhenClaimsAreAuthorized(
            claims: [new("UserType", "registered")],
            requirement: new() { { "UserType", "registered" } },
            configureServices: services => services.AddSingleton(parser.Object));

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
        await ThenTheResponseBodyShouldBeEmpty();
    }

    [Theory]
    [InlineData("registered", HttpStatusCode.OK)]
    [InlineData("guest", HttpStatusCode.Forbidden)]
    [Trait("Commit", "b8951c4")] // https://github.com/ThreeMammals/Ocelot/commit/b8951c4698a7f9d4f9bc234f9e62e397554410cc
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_require_static_claim_value(string claimValue, HttpStatusCode expectedStatusCode)
    {
        await WhenClaimsAreAuthorized(
            claims: [new("UserType", claimValue)],
            requirement: new() { { "UserType", "registered" } });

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
        await WhenClaimsAreAuthorized(
            claims: [new("userid", claimValue)],
            requirement: new() { { "userid", "{userId}" } },
            upstreamPathTemplate: "/users/{userId}",
            url: "/users/14");

        ThenTheStatusCodeShouldBe(expectedStatusCode);
    }

    [Fact]
    [Trait("Feat", "854")] // https://github.com/ThreeMammals/Ocelot/issues/854
    [Trait("PR", "855")] // https://github.com/ThreeMammals/Ocelot/pull/855
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_403_Forbidden_when_dynamic_claim_has_no_matching_placeholder()
    {
        await WhenClaimsAreAuthorized(
            claims: [new("userid", "14")],
            requirement: new() { { "userid", "{missingId}" } });

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("Feat", "854")] // https://github.com/ThreeMammals/Ocelot/issues/854
    [Trait("PR", "855")] // https://github.com/ThreeMammals/Ocelot/pull/855
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_403_Forbidden_when_dynamic_claim_has_ambiguous_placeholders()
    {
        var finder = new Mock<IPlaceholderNameAndValueFinder>();
        finder
            .Setup(x => x.Find(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new OkResponse<List<PlaceholderNameAndValue>>(
            [
                new("{userId}", "14"),
                new("{userId}", "15"),
            ]));

        await WhenClaimsAreAuthorized(
            claims: [new("userid", "14")],
            requirement: new() { { "userid", "{userId}" } },
            upstreamPathTemplate: "/users/{userId}",
            url: "/users/14",
            configureServices: services => services.AddSingleton(finder.Object));

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [Trait("Feat", "1337")] // https://github.com/ThreeMammals/Ocelot/pull/1337
    [Trait("PR", "1337")] // https://github.com/ThreeMammals/Ocelot/pull/1337
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_200_OK_when_required_claim_type_is_present(string requiredValue)
    {
        await WhenClaimsAreAuthorized(
            claims: [new("UserType", "registered")],
            requirement: new() { { "UserType", requiredValue } });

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
        await WhenClaimsAreAuthorized(
            claims: [new("OtherType", "registered")],
            requirement: new() { { "UserType", requiredValue } });

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
        await ThenTheResponseBodyShouldBeEmpty();
    }

    private async Task WhenClaimsAreAuthorized(
        IEnumerable<KeyValuePair<string, string>> claims,
        Dictionary<string, string> requirement,
        string upstreamPathTemplate = null,
        string url = "/",
        Action<IServiceCollection> configureServices = null)
    {
        var testName = TestName();
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        route.RouteClaimsRequirement = requirement;
        if (upstreamPathTemplate is not null)
        {
            route.UpstreamPathTemplate = upstreamPathTemplate;
            route.DownstreamPathTemplate = upstreamPathTemplate;
        }

        var configuration = GivenConfiguration(route);
        await GivenThereIsExternalJwtSigningService(NoScopes, CancelMe);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(services =>
        {
            WithJwtBearerAuthentication(services);
            configureServices?.Invoke(services);
        });
        GivenThereIsAServiceRunningOn(port, HttpStatusCode.OK, "Authorized");
        await GivenIHaveATokenWithClaims(claims, testName);
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway(url);
    }
}
