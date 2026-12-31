using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Ocelot.Authorization;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Responses;
using System.Security.Claims;

namespace Ocelot.UnitTests.Authorization;

public class AuthorizationMiddlewareTests : UnitTest
{
    private readonly Mock<IClaimsAuthorizer> _claimsAuthorizer;
    private readonly Mock<IScopesAuthorizer> _scopesAuthorizer;
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly AuthorizationMiddleware _middleware;
    private readonly RequestDelegate _next;
    private readonly DefaultHttpContext _httpContext;
    private const string Bearer = "Bearer";

    public AuthorizationMiddlewareTests()
    {
        _httpContext = new DefaultHttpContext();
        _claimsAuthorizer = new Mock<IClaimsAuthorizer>();
        _scopesAuthorizer = new Mock<IScopesAuthorizer>();
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _loggerFactory.Setup(x => x.CreateLogger<AuthorizationMiddleware>()).Returns(_logger.Object);
        _next = context => Task.CompletedTask;
        _middleware = new AuthorizationMiddleware(_next, _claimsAuthorizer.Object, _scopesAuthorizer.Object, _loggerFactory.Object);

        _logger.Setup(x => x.LogWarning(It.IsAny<Func<string>>()))
            .Callback<Func<string>>(_warnings.Add);
    }

    private readonly List<Func<string>> _warnings = new();
    private List<string> GetWarnings() => _warnings.Select(w => w()).ToList();

    [Fact]
    [Trait("Release", "1.1.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/1.1.0
    public async Task Should_call_authorization_service()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder().Build())
            .WithUpstreamHttpMethod([HttpMethods.Get])
            /*.WithAuthenticationOptions(new(new("authScheme")))*/
            .WithRouteClaimsRequirement(new() { { "k", "v" } })
            .Build();
        GivenTheDownStreamRouteIs(new(), route);
        GivenClaimsAuthorizerReturns(new OkResponse<bool>(true));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenClaimsAuthorizerIsCalled();
    }

    [Fact]
    [Trait("Feat", "100")] // https://github.com/ThreeMammals/Ocelot/issues/100
    [Trait("PR", "104")] // https://github.com/ThreeMammals/Ocelot/pull/104
    [Trait("Release", "1.4.5")] // https://github.com/ThreeMammals/Ocelot/releases/tag/1.4.5
    public async Task Should_call_scopes_authorizer_when_route_is_authenticated()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder().Build())
            .WithUpstreamHttpMethod([HttpMethods.Get])
            .WithAuthenticationOptions(new(new("authScheme")))
            .Build();
        GivenTheDownStreamRouteIs(new(), route);
        GivenScopesAuthorizerReturns(new OkResponse<bool>(true));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenScopesAuthorizerIsCalled();
    }

    [Fact]
    [Trait("Feat", "100")] // https://github.com/ThreeMammals/Ocelot/issues/100
    [Trait("PR", "104")] // https://github.com/ThreeMammals/Ocelot/pull/104
    [Trait("Release", "1.4.5")] // https://github.com/ThreeMammals/Ocelot/releases/tag/1.4.5
    public async Task Invoke_RouteIsAuthenticated_WhenScopesAuthorizerError_ShouldUpsertErrors()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new(new("authScheme")))
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder().WithOriginalValue("/test").Build())
            .Build();
        var response = new ErrorResponse<bool>(new ScopeNotAuthorizedError("No match"));
        GivenTheDownStreamRouteIs(new(), route);
        GivenScopesAuthorizerReturns(response);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenScopesAuthorizerIsCalled();
#if DEBUG
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
        var warnings = GetWarnings();
        Assert.Contains($"The '/test' route encountered authorization errors due to user scopes:{Environment.NewLine}ScopeNotAuthorizedError: No match", warnings);
#endif
        var errors = _httpContext.Items.Errors();
        Assert.NotEmpty(errors);
        Assert.Contains(response.Errors[0], errors);
        var actual = Assert.Single(errors);
        Assert.Same(response.Errors[0], actual);
        Assert.Equal("No match", actual.Message);
    }

    [Fact]
    [Trait("Feat", "100")] // https://github.com/ThreeMammals/Ocelot/issues/100
    [Trait("PR", "104")] // https://github.com/ThreeMammals/Ocelot/pull/104
    [Trait("Release", "1.4.5")] // https://github.com/ThreeMammals/Ocelot/releases/tag/1.4.5
    public async Task Invoke_AuthenticatedRoute_WhenScopesAreNotAuthorized_ShouldSetUnauthorizedError()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, ["Test"]))
            .Build();
        GivenTheDownStreamRouteIs(new(), route);
        GivenScopesAuthorizerReturns(new OkResponse<bool>(false));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.IsType<UnauthorizedError>(Assert.Single(_httpContext.Items.Errors()));
    }

    [Theory]
    [Trait("PR", "2446")] // https://github.com/ThreeMammals/Ocelot/pull/2446
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    [Trait("Bug", "GHSA-3jpf-4rxj-6xx5")] // https://github.com/ThreeMammals/Ocelot/security/advisories/GHSA-3jpf-4rxj-6xx5
    [InlineData("POST")]
    [InlineData("DELETE")]
    public async Task Should_authorize_options_request_if_route_transforms_method(string downstreamMethod)
    {
        // Arrange
        GivenTheDownStreamRouteIs(new(), GivenOptionsRoute(downstreamMethod));
        _httpContext.Request.Method = HttpMethods.Options;
        GivenScopesAuthorizerReturns(new OkResponse<bool>(true));
        GivenClaimsAuthorizerReturns(new OkResponse<bool>(false));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenScopesAuthorizerIsCalled();
        ThenClaimsAuthorizerIsCalled();
        var error = Assert.Single(_httpContext.Items.Errors());
        Assert.IsType<UnauthorizedError>(error);
    }

    [Theory]
    [Trait("PR", "2446")] // https://github.com/ThreeMammals/Ocelot/pull/2446
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    [Trait("Bug", "GHSA-3jpf-4rxj-6xx5")] // https://github.com/ThreeMammals/Ocelot/security/advisories/GHSA-3jpf-4rxj-6xx5
    [InlineData(null)]
    [InlineData("OPTIONS")]
    public async Task Should_not_authorize_options_request_if_it_is_forwarded_as_options(string downstreamMethod)
    {
        // Arrange
        GivenTheDownStreamRouteIs(new(), GivenOptionsRoute(downstreamMethod));
        _httpContext.Request.Method = HttpMethods.Options;

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenScopesAuthorizerIsCalled(Times.Never);
        ThenClaimsAuthorizerIsCalled(Times.Never);
        Assert.Empty(_httpContext.Items.Errors());
    }

    [Fact]
    [Trait("PR", "1387")]
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_add_bearer_insufficient_scope_challenge()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(
                ["read:items", "write:items"],
                [Bearer]))
            .Build();
        GivenTheDownStreamRouteIs(new(), route);
        GivenScopesAuthorizerReturns(
            new ErrorResponse<bool>(new ScopeNotAuthorizedError("Insufficient scope")));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.Equal(
            "Bearer error=\"insufficient_scope\", scope=\"read:items write:items\"",
            _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }

    [Theory]
    [InlineData("Basic", new[] { "read:items" })]
    [InlineData("Bearer", null)]
    [Trait("PR", "1387")]
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_not_add_insufficient_scope_challenge(
        string scheme,
        string[] scopes)
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(
                scopes?.ToList(),
                [scheme]))
            .Build();
        GivenTheDownStreamRouteIs(new(), route);
        GivenScopesAuthorizerReturns(
            new ErrorResponse<bool>(new ScopeNotAuthorizedError("Insufficient scope")));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.False(_httpContext.Response.Headers.ContainsKey(HeaderNames.WWWAuthenticate));
    }

    [Fact]
    [Trait("PR", "1387")]
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Invoke_AuthorizedRoute_WhenClaimsAuthorizerErrors_ShouldUpsertErrors()
    {
        // Arrange
        var expected = new UnauthorizedError("Unable to authorize claims");
        var route = new DownstreamRouteBuilder()
            .WithRouteClaimsRequirement(new() { { "scope", "read" } })
            .Build();
        GivenTheDownStreamRouteIs(new(), route);
        GivenClaimsAuthorizerReturns(new ErrorResponse<bool>(expected));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.Same(expected, Assert.Single(_httpContext.Items.Errors()));
    }

    private static DownstreamRoute GivenOptionsRoute(string downstreamMethod) => new DownstreamRouteBuilder()
        .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder().Build())
        .WithUpstreamHttpMethod([HttpMethods.Options])
        .WithDownStreamHttpMethod(downstreamMethod)
        .WithAuthenticationOptions(new(new("authScheme")))
        .WithRouteClaimsRequirement(new() { { "k", "v" } })
        .Build();

    private void GivenTheDownStreamRouteIs(List<PlaceholderNameAndValue> templatePlaceholderNameAndValues, DownstreamRoute downstreamRoute)
    {
        _httpContext.Items.UpsertTemplatePlaceholderNameAndValues(templatePlaceholderNameAndValues);
        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private void GivenScopesAuthorizerReturns(Response<bool> expected) => _scopesAuthorizer
            .Setup(x => x.Authorize(It.IsAny<ClaimsPrincipal>(), It.IsAny<List<string>>()))
            .Returns(expected);

    private void GivenClaimsAuthorizerReturns(Response<bool> expected) => _claimsAuthorizer
            .Setup(x => x.Authorize(It.IsAny<ClaimsPrincipal>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(expected);

    private void ThenScopesAuthorizerIsCalled(Func<Times> times = null)
        => _scopesAuthorizer.Verify(
            x => x.Authorize(It.IsAny<ClaimsPrincipal>(), It.IsAny<List<string>>()),
            times ?? Times.Once);
    private void ThenClaimsAuthorizerIsCalled(Func<Times> times = null)
        => _claimsAuthorizer.Verify(
            x => x.Authorize(It.IsAny<ClaimsPrincipal>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<List<PlaceholderNameAndValue>>()),
            times ?? Times.Once);
}
