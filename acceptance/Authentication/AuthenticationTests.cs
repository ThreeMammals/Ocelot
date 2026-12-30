using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using Ocelot.DependencyInjection;

namespace Ocelot.Acceptance.Authentication;

// For GivenThereIsExternalJwtSigningService methods
#pragma warning disable xUnit1051 // Calls to methods which accept CancellationToken should use TestContext.Current.CancellationToken

public sealed class AuthenticationTests : AuthSteps
{
    [Fact]
    [Trait("PR", "1390")] // https://github.com/ThreeMammals/Ocelot/pull/1390
    [Trait("Release", "17.0.1")] // https://github.com/ThreeMammals/Ocelot/releases/tag/17.0.1
    public async Task Should_return_401_using_identity_server_access_token()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port, method: HttpMethods.Post);
        var configuration = GivenConfiguration(route);

        await GivenThereIsExternalJwtSigningService();
        GivenThereIsAServiceRunningOn(port, HttpStatusCode.Created, string.Empty);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        await WhenIPostUrlOnTheApiGateway("/", "postContent");
        ThenTheStatusCodeShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("PR", "1390")] // https://github.com/ThreeMammals/Ocelot/pull/1390
    [Trait("Release", "17.0.1")] // https://github.com/ThreeMammals/Ocelot/releases/tag/17.0.1
    public async Task Should_return_response_200_using_identity_server()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        var configuration = GivenConfiguration(route);

        GivenThereIsAServiceRunningOn(port, HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        await GivenThereIsExternalJwtSigningService();
        await GivenIHaveAToken();
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    [Trait("PR", "1390")] // https://github.com/ThreeMammals/Ocelot/pull/1390
    [Trait("Release", "17.0.1")] // https://github.com/ThreeMammals/Ocelot/releases/tag/17.0.1
    public async Task Should_return_response_401_using_identity_server_with_token_requested_for_other_api()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        var configuration = GivenConfiguration(route);

        GivenThereIsAServiceRunningOn(port, HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithOtherApiBearerAuthentication);
        await GivenThereIsExternalJwtSigningService();
        await GivenIHaveAToken("api2");
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.Unauthorized);
    }
    private static void WithOtherApiAudience(JwtBearerOptions o)
    {
        o.Audience = "other.api.com";
        o.TokenValidationParameters.ValidAudience = "other.api.com";
    }
    private void WithOtherApiBearerAuthentication(IServiceCollection services)
    {
        services.AddOcelot();
        Action<JwtBearerOptions> configureOptions = WithThreemammalsOptions;
        services.AddAuthentication().AddJwtBearer(configureOptions + WithOtherApiAudience);
    }

    [Fact]
    [Trait("PR", "1390")] // https://github.com/ThreeMammals/Ocelot/pull/1390
    [Trait("Release", "17.0.1")] // https://github.com/ThreeMammals/Ocelot/releases/tag/17.0.1
    public async Task Should_return_201_using_identity_server_access_token()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port, method: HttpMethods.Post);
        var configuration = GivenConfiguration(route);

        GivenThereIsAServiceRunningOn(port, HttpStatusCode.Created);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        await GivenThereIsExternalJwtSigningService();
        await GivenIHaveAToken();
        GivenIHaveAddedATokenToMyRequest();
        await WhenIPostUrlOnTheApiGateway("/", "postContent");
        ThenTheStatusCodeShouldBe(HttpStatusCode.Created);
    }

    [Theory]
    [Trait("PR", "2114")] // https://github.com/ThreeMammals/Ocelot/pull/2114
    [Trait("Feat", "842")] // https://github.com/ThreeMammals/Ocelot/issues/842
    [Trait("Release", "24.1.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/24.1.0
    [InlineData(true, HttpStatusCode.OK)]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    public async Task Should_use_global_authentication(bool hasToken, HttpStatusCode status)
    {
        var testName = TestName();
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        route.AuthenticationOptions.AuthenticationProviderKeys = []; // no route auth!
        var configuration = GivenConfiguration(route);
        configuration.GlobalConfiguration = GivenGlobalAuthConfiguration();

        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        GivenThereIsAServiceRunningOn(port, HttpStatusCode.OK);
        await GivenThereIsExternalJwtSigningService();
        await GivenIHaveAddedATokenToMyRequestIfRequired(hasToken);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(status);
        await ThenTheResponseBodyShouldBeAsync(hasToken ? Body() : string.Empty);
    }

    private Task GivenIHaveAddedATokenToMyRequestIfRequired(bool hasToken) => hasToken
        ? GivenIHaveAToken().ContinueWith(t => GivenIHaveAddedATokenToMyRequest())
        : Task.CompletedTask;

    [Fact]
    [Trait("PR", "2114")] // https://github.com/ThreeMammals/Ocelot/pull/2114
    [Trait("Feat", "842")] // https://github.com/ThreeMammals/Ocelot/issues/842
    [Trait("Release", "24.1.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/24.1.0
    public async Task Should_allow_anonymous_route_and_return_200_when_global_auth_options_and_no_token()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port, allowAnonymous: true);
        route.AuthenticationOptions.AuthenticationProviderKeys = [];
        var configuration = GivenConfiguration(route);
        configuration.GlobalConfiguration = GivenGlobalAuthConfiguration();

        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        GivenThereIsAServiceRunningOn(port, HttpStatusCode.OK);
        await GivenThereIsExternalJwtSigningService();
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBeOk();
        await ThenTheResponseBodyAsync();
    }

    [Fact]
    [Trait("Feat", "585")] // https://github.com/ThreeMammals/Ocelot/issues/585
    [Trait("Feat", "2316")] // https://github.com/ThreeMammals/Ocelot/issues/2316
    [Trait("PR", "2336")] // https://github.com/ThreeMammals/Ocelot/pull/2336
    [Trait("Release", "24.1.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/24.1.0
    public async Task ShouldApplyGlobalAuthenticationOptions_ForStaticRoutes()
    {
        var ports = PortFinder.GetPorts(3);
        var route1 = GivenAuthRoute(ports[0], "/route1",
            options: null); // no opts -> use global opts
        var route2 = GivenAuthRoute(ports[1], "/route2",
            GivenOptions(false, ["api"], ["test", JwtBearerDefaults.AuthenticationScheme]));
        var route3 = GivenAuthRoute(ports[2], "/noAuthorization",
            GivenOptions(false, ["invalid-scope"]));
        var configuration = GivenConfiguration(route1, route2, route3); // static routes come to Routes collection
        var globalOptions = configuration.GlobalConfiguration.AuthenticationOptions
            = new(GivenOptions(false, ["apiGlobal"], [JwtBearerDefaults.AuthenticationScheme]));

        void WithOAuthNotConfigured(IServiceCollection services) => services
            .AddAuthentication()
            .AddOAuth(route2.AuthenticationOptions.AuthenticationProviderKeys[0],
                opts => opts.ClientSecret = "bla-bla... actually, there are no options"); // -> 'test' scheme and it is registered now, but the auth will fail
        Action<IServiceCollection> withAuth = WithJwtBearerAuthentication;
        withAuth += WithOAuthNotConfigured;

        var scopes = new string[] { "api", "apiGlobal", "Mr.Who" };

        GivenThereIsAServiceRunningOnPath(ports[0], "/route1");
        GivenThereIsAServiceRunningOnPath(ports[1], "/route2");
        GivenThereIsAServiceRunningOnPath(ports[2], "/noAuthorization");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(withAuth);
        await GivenThereIsExternalJwtSigningService(scopes);
        await GivenIHaveAToken(globalOptions.AllowedScopes[0], null, null, null, TestName());
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/route1");
        ThenTheStatusCodeShouldBeOk();
        await ThenTheResponseBodyAsync();

        await GivenIHaveAToken(route2.AuthenticationOptions.AllowedScopes[0], null, null, null, TestName());
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/route2");
        ThenTheStatusCodeShouldBeOk();
        await ThenTheResponseBodyAsync();

        await GivenIHaveAToken("Mr.Who", null, null, null, TestName()); // should be different scope of route #3 which is "invalid-scope"
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/noAuthorization");
        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
        await ThenTheResponseBodyShouldBeEmpty();
    }

    [Fact]
    [Trait("Feat", "585")] // https://github.com/ThreeMammals/Ocelot/issues/585
    [Trait("Feat", "2316")] // https://github.com/ThreeMammals/Ocelot/issues/2316
    [Trait("PR", "2336")] // https://github.com/ThreeMammals/Ocelot/pull/2336
    [Trait("Release", "24.1.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/24.1.0
    public async Task ShouldApplyGlobalGroupAuthenticationOptions_ForStaticRoutes_WhenRouteOptsHasAKey()
    {
        // 1st route
        var ports = PortFinder.GetPorts(3);
        var route1 = GivenAuthRoute(ports[0], "/route1", options: null); // no opts -> no auth at all
        route1.Key = null; // 1st route is not in the global group

        // 2nd route
        var route2 = GivenAuthRoute(ports[1], "/route2", options: null); // 2nd route opts will be applied from global ones
        route2.Key = "R2"; // 2nd route is in the group

        // 3rd route
        var route3 = GivenAuthRoute(ports[2], "/noAuthorization",
            GivenOptions(false, ["invalid-scope"], [JwtBearerDefaults.AuthenticationScheme]));

        var configuration = GivenConfiguration(route1, route2, route3);
        var globalOptions = configuration.GlobalConfiguration.AuthenticationOptions
            = new(GivenOptions(false, ["apiGlobal"], [JwtBearerDefaults.AuthenticationScheme]))
            {
                RouteKeys = ["R2"],
            };
        var scopes = new string[] { "api", "apiGlobal", "Mr.Who" };

        GivenThereIsAServiceRunningOnPath(ports[0], "/route1");
        GivenThereIsAServiceRunningOnPath(ports[1], "/route2");
        GivenThereIsAServiceRunningOnPath(ports[2], "/noAuthorization");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        await GivenThereIsExternalJwtSigningService(scopes);

        await GivenIHaveAToken("Mr.Who", testName: TestName());
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/route1");
        ThenTheStatusCodeShouldBeOk(); // auth is switched off and the scope doesn't matter
        await ThenTheResponseBodyAsync();

        await GivenIHaveAToken(globalOptions.AllowedScopes[0], testName: TestName());
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/route2");
        ThenTheStatusCodeShouldBeOk(); // global scope has been accepted
        await ThenTheResponseBodyAsync();

        await GivenIHaveAToken("Mr.Who", testName: TestName()); // should be different scope of route #3 which is "invalid-scope"
        GivenIHaveAddedATokenToMyRequest();
        await WhenIGetUrlOnTheApiGateway("/noAuthorization");
        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
        await ThenTheResponseBodyShouldBeEmpty();
    }

    [Theory]
    [Trait("PR", "2446")] // https://github.com/ThreeMammals/Ocelot/pull/2446
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    [Trait("Bug", "GHSA-3jpf-4rxj-6xx5")] // https://github.com/ThreeMammals/Ocelot/security/advisories/GHSA-3jpf-4rxj-6xx5
    [InlineData(null, HttpStatusCode.OK)] // forwarded as OPTIONS, so authentication is skipped
    [InlineData("OPTIONS", HttpStatusCode.OK)]
    [InlineData("POST", HttpStatusCode.Unauthorized)] // transformed to POST, so authentication is required
    [InlineData("DELETE", HttpStatusCode.Unauthorized)]
    public async Task Should_skip_authentication_of_options_request_only_if_it_is_forwarded_as_options(string downstreamMethod, HttpStatusCode expected)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port, method: HttpMethods.Options);
        route.DownstreamHttpMethod = downstreamMethod;
        var configuration = GivenConfiguration(route);

        GivenThereIsAServiceRunningOn(port, HttpStatusCode.OK);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithJwtBearerAuthentication);
        await GivenThereIsExternalJwtSigningService();
        await WhenIOptionsUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(expected);
    }
    private const string Bearer = JwtBearerDefaults.AuthenticationScheme;

    [Fact]
    [Trait("PR", "1387")] // https://github.com/ThreeMammals/Ocelot/pull/1387
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_401_Unauthorized_with_WWW_Authenticate_header()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        var configuration = GivenConfiguration(route);
        GivenThereIsAConfiguration(configuration);
        await GivenOcelotIsRunningAsync(WithJwtBearerAuthentication);
        await GivenThereIsExternalJwtSigningService();
        GivenIHaveAddedATokenToMyRequest(null); // no auth token
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.Unauthorized);
        ThenTheResponseHeaderIs(HeaderNames.WWWAuthenticate, $"{Bearer} error=\"invalid_token\"");
    }

    [Fact]
    [Trait("PR", "1387")] // https://github.com/ThreeMammals/Ocelot/pull/1387
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_401_Unauthorized_preserving_origin_www_authenticate_headers()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port, allowAnonymous: true);
        var configuration = GivenConfiguration(route);

        GivenThereIsAConfiguration(configuration);
        static Task Map401UnauthorizedWithRealmStrategy(HttpContext context)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.Append(HeaderNames.WWWAuthenticate, "Basic realm=\"origin\"");
            context.Response.Headers.Append(HeaderNames.WWWAuthenticate, $"{Bearer} realm=\"origin\"");
            return context.Response.WriteAsync(string.Empty, context.RequestAborted);
        }
        GivenThereIsAServiceRunningOn(port, "/", Map401UnauthorizedWithRealmStrategy);
        await GivenOcelotIsRunningAsync(WithJwtBearerAuthentication);

        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheStatusCodeShouldBe(HttpStatusCode.Unauthorized);
        ThenTheResponseHeaderIs(HeaderNames.WWWAuthenticate, $"Basic realm=\"origin\",{Bearer} realm=\"origin\"");
    }

    [Fact]
    [Trait("PR", "1387")] // https://github.com/ThreeMammals/Ocelot/pull/1387
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_401_Unauthorized_having_configured_bearer_challenge_parameters()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        route.AuthenticationOptions.BearerRealm = "api.ocelot.net";
        route.AuthenticationOptions.BearerErrorDescription = "The access token is invalid";
        route.AuthenticationOptions.BearerResourceMetadata = "https://api.ocelot.net/.well-known/oauth-protected-resource";
        var configuration = GivenConfiguration(route);

        GivenThereIsAConfiguration(configuration);
        await GivenOcelotIsRunningAsync(WithJwtBearerAuthentication);
        await GivenThereIsExternalJwtSigningService();
        GivenIHaveAddedATokenToMyRequest(null);

        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheStatusCodeShouldBe(HttpStatusCode.Unauthorized);
        ThenTheResponseHeaderIs(HeaderNames.WWWAuthenticate,
            $"{Bearer} realm=\"api.ocelot.net\", error=\"invalid_token\", error_description=\"The access token is invalid\", resource_metadata=\"https://api.ocelot.net/.well-known/oauth-protected-resource\"");
    }

    [Fact]
    [Trait("PR", "1387")] // https://github.com/ThreeMammals/Ocelot/pull/1387
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_403_Forbidden_having_bearer_insufficient_scope_challenge()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port, scopes: ["required"]);
        var configuration = GivenConfiguration(route);

        GivenThereIsAConfiguration(configuration);
        await GivenOcelotIsRunningAsync(WithJwtBearerAuthentication);
        await GivenThereIsExternalJwtSigningService(["required"]);
        await GivenIHaveAToken("read");
        GivenIHaveAddedATokenToMyRequest();

        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
        ThenTheResponseHeaderIs(HeaderNames.WWWAuthenticate, $"{Bearer} error=\"insufficient_scope\", scope=\"required\"");
    }

    [Fact]
    [Trait("PR", "1387")] // https://github.com/ThreeMammals/Ocelot/pull/1387
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_200_OK_hiding_credentials_when_configured()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port, allowAnonymous: true);
        route.AuthenticationOptions.HideCredentials = true;
        var configuration = GivenConfiguration(route);
        static Task MapAuthorizationHeaders(HttpContext context)
        {
            var authorization = context.Request.Headers.ContainsKey(HeaderNames.Authorization);
            var proxyAuthorization = context.Request.Headers.ContainsKey("Proxy-Authorization");
            return context.Response.WriteAsync($"Authorization={authorization};Proxy-Authorization={proxyAuthorization}", context.RequestAborted);
        }
        GivenThereIsAServiceRunningOn(port, "/", MapAuthorizationHeaders);
        GivenThereIsAConfiguration(configuration);
        await GivenOcelotIsRunningAsync(WithJwtBearerAuthentication);
        ocelotClient.DefaultRequestHeaders.Authorization = new(Bearer, "secret");
        ocelotClient.DefaultRequestHeaders.TryAddWithoutValidation("Proxy-Authorization", "Basic proxy-secret");

        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Authorization=False;Proxy-Authorization=False");
    }

    [Fact]
    [Trait("PR", "1387")] // https://github.com/ThreeMammals/Ocelot/pull/1387
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_return_403_Forbidden_rejecting_credentials_over_plain_http_when_required()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        route.AuthenticationOptions.RequireHttps = true; // !!!
        var configuration = GivenConfiguration(route);

        GivenThereIsAConfiguration(configuration);
        await GivenOcelotIsRunningAsync(WithJwtBearerAuthentication);
        ocelotClient.DefaultRequestHeaders.Authorization = new(Bearer, "secret");

        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheStatusCodeShouldBe(HttpStatusCode.Forbidden);
    }
}
#pragma warning restore xUnit1051 // Calls to methods which accept CancellationToken should use TestContext.Current.CancellationToken
