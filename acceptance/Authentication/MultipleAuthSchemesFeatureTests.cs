using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Ocelot.DependencyInjection;
using Ocelot.Testing.Authentication;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;

namespace Ocelot.Acceptance.Authentication;

public sealed class MultipleAuthSchemesFeatureTests : AuthSteps
{
    private string[] _serverUrls;
    private BearerToken[] _tokens;

    public MultipleAuthSchemesFeatureTests() : base()
    {
        _serverUrls = [];
        _tokens = [];
    }

    private MultipleAuthSchemesFeatureTests Setup(int totalSchemes)
    {
        _serverUrls = new string[totalSchemes];
        _tokens = new BearerToken[totalSchemes];
        return this;
    }

    [Theory]
    [Trait("PR", "1870")] // https://github.com/ThreeMammals/Ocelot/pull/1870
    [Trait("Feat", "740")] // https://github.com/ThreeMammals/Ocelot/issues/740
    [Trait("Feat", "1580")] // https://github.com/ThreeMammals/Ocelot/issues/1580
    [Trait("Release", "23.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/23.0.0
    [InlineData("Test1", "Test2")] // with multiple schemes
    [InlineData(JwtBearerDefaults.AuthenticationScheme, "Test")] // with default scheme
    [InlineData("Test", JwtBearerDefaults.AuthenticationScheme)] // with default scheme
    public async Task Should_authenticate_using_multiple_schemes(string scheme1, string scheme2)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port, scheme: "bla-bla"); //, validScope: "api2"); // TODO Need further dev
        string[] authSchemes = [scheme1, scheme2];
        route.AuthenticationOptions.AuthenticationProviderKeys = authSchemes;
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port);
        GivenThereIsAConfiguration(configuration);
        Setup(authSchemes.Length);
        await GivenThereIsExternalJwtSigningService(0, "invalid", "unknown");
        await GivenThereIsExternalJwtSigningService(1, "api1", "api2");
        GivenOcelotIsRunningWithIdentityServerAuthSchemes("api2", authSchemes);
        await GivenIHaveTokenWithScope(0, "invalid"); // authentication should fail because of invalid scope
        await GivenIHaveTokenWithScope(1, "api2"); // authentication should succeed
        GivenIHaveAddedAllAuthHeaders(authSchemes);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBeOk();
        await ThenTheResponseBodyAsync();
    }

    private async Task GivenThereIsExternalJwtSigningService(int index, params string[] extraScopes)
    {
        _serverUrls[index] = await GivenThereIsExternalJwtSigningService(extraScopes, CancelMe);
    }

    private async Task GivenIHaveTokenWithScope(int index, string scope, [CallerMemberName] string testName = "")
    {
        string url = _serverUrls[index];
        _tokens[index] = await GivenIHaveAToken(scope, null, url, testName);
    }

    private void GivenIHaveAddedAllAuthHeaders(string[] schemes)
    {
        // Assume default scheme token is attached as "Authorization" header, for example "Bearer"
        // But default authentication setup should be ignored in multiple schemes scenario
        ocelotClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "failed");

        for (int i = 0; i < schemes.Length && i < _tokens.Length; i++)
        {
            var token = _tokens[i];
            var header = AuthHeaderName(schemes[i]);
            var hvalue = new AuthenticationHeaderValue(token.TokenType, token.AccessToken);
            GivenIAddAHeader(header, hvalue.ToString());
        }
    }

    private static string AuthHeaderName(string scheme) => $"Oc-{HeaderNames.Authorization}-{scheme}";

    private void WithBearerOptions(JwtBearerOptions o, string scheme, string issuerUrl)
    {
        AuthenticationTokenRequest request = AuthTokens[issuerUrl];
        string authority = new Uri(JwtSigningServerUrl).Authority;
        o.Audience = request.Audience;
        o.Authority = authority;
        o.RequireHttpsMetadata = false;
        o.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidIssuer = authority,
            ValidateAudience = true,
            ValidAudience = request.Audience, // ocelotClient.BaseAddress.Authority,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = request.IssuerSigningKey(),
        };
        o.ForwardDefaultSelector = (context) => // TODO TokenRetriever ?
        {
            var headers = context.Request.Headers;
            var name = AuthHeaderName(scheme);
            if (headers.TryGetValue(name, out StringValues value))
            {
                // Redirect to default authentication handler which is (JwtAuthHandler) aka (Bearer)
                headers[HeaderNames.Authorization] = value;
                return scheme;
            }

            // Something wrong with the setup: no headers, no tokens.
            // Redirect to default scheme to read token from default header
            return JwtBearerDefaults.AuthenticationScheme;
        };
    }

    private void GivenOcelotIsRunningWithIdentityServerAuthSchemes(string validScope, params string[] schemes)
    {
        GivenOcelotIsRunning(services =>
        {
            var ocelot = services.AddOcelot();
            var auth = services.AddAuthentication(o =>
            {
                o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                o.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            });
            for (int i = 0; i < schemes.Length; i++)
            {
                var scheme = schemes[i];
                var issuerUrl = _serverUrls[i];
                auth.AddJwtBearer(scheme,
                    o => WithBearerOptions(o, scheme, issuerUrl));
            }
        });
    }

    [Theory]
    [Trait("PR", "1387")] // https://github.com/ThreeMammals/Ocelot/pull/1387
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    [InlineData("Basic", "Bearer", "Basic realm=\"api.ocelot.net\",Bearer error=\"invalid_token\"")]
    [InlineData("Bearer", "Custom", "Bearer error=\"invalid_token\",Custom")]
    public async Task Should_return_multiple_401_www_authenticate_challenges(string scheme1, string scheme2, string expected)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenAuthRoute(port);
        route.AuthenticationOptions.AuthenticationProviderKeys = [scheme1, scheme2];
        var configuration = GivenConfiguration(route);

        GivenThereIsAConfiguration(configuration);
        await GivenThereIsExternalJwtSigningService();
        void WithAuthChallengeHandlers(IServiceCollection services)
        {
            WithJwtBearerAuthentication(services);
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, BasicChallengeHandler>("Basic", _ => { })
                .AddScheme<AuthenticationSchemeOptions, CustomChallengeHandler>("Custom", _ => { });
        }
        GivenOcelotIsRunning(WithAuthChallengeHandlers);
        GivenIHaveAddedATokenToMyRequest(null);

        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheStatusCodeShouldBe(HttpStatusCode.Unauthorized);
        ThenTheResponseHeaderIs(HeaderNames.WWWAuthenticate, expected);
    }

    private abstract class ChallengeHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        protected ChallengeHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
            : base(options, logger, encoder) { }

        protected abstract string Challenge { get; }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
            => Task.FromResult(AuthenticateResult.Fail("No credentials"));

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.Headers.Append(HeaderNames.WWWAuthenticate, Challenge);
            return Task.CompletedTask;
        }
    }

    private sealed class BasicChallengeHandler : ChallengeHandler
    {
        public BasicChallengeHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
            : base(options, logger, encoder) { }

        protected override string Challenge => "Basic realm=\"api.ocelot.net\"";
    }

    private sealed class CustomChallengeHandler : ChallengeHandler
    {
        public CustomChallengeHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
            : base(options, logger, encoder) { }

        protected override string Challenge => "Custom";
    }
}
