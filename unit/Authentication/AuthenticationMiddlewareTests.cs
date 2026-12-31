using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.File;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Security;
using System.Security.Claims;
using System.Security.Principal;
using System.Text;
using AuthenticationMiddleware = Ocelot.Authentication.AuthenticationMiddleware;
using AuthenticationOptions = Ocelot.Configuration.AuthenticationOptions;

namespace Ocelot.UnitTests.Authentication;

public class AuthenticationMiddlewareTests : UnitTest
{
    private const string Bearer = JwtBearerDefaults.AuthenticationScheme;

    private readonly Mock<IAuthenticationService> _authentication;
    private readonly Mock<IOcelotLoggerFactory> _factory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IServiceProvider> _serviceProvider;
    private readonly DefaultHttpContext _httpContext;

    private AuthenticationMiddleware _middleware;
    private RequestDelegate _next;
    private bool _isNextCalled;

    public AuthenticationMiddlewareTests()
    {
        _authentication = new Mock<IAuthenticationService>();
        _serviceProvider = new Mock<IServiceProvider>();
        _serviceProvider.Setup(sp => sp.GetService(typeof(IAuthenticationService))).Returns(_authentication.Object);
        _httpContext = new DefaultHttpContext
        {
            RequestServices = _serviceProvider.Object,
        };
        _factory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _factory.Setup(x => x.CreateLogger<AuthenticationMiddleware>()).Returns(_logger.Object);
        _logger.Setup(x => x.LogInformation(It.IsAny<Func<string>>()))
            .Callback<Func<string>>(f => _logInformationMessages.Add(f.Invoke()));
        _logger.Setup(x => x.LogWarning(It.IsAny<Func<string>>()))
            .Callback<Func<string>>(f => _logWarningMessages.Add(f.Invoke()));
    }

    [Fact]
    public void MiddlewareName_Cstor_ReturnsTypeName()
    {
        // Arrange
        _isNextCalled = false;
        _next = (context) =>
        {
            _isNextCalled = true;
            return Task.CompletedTask;
        };
        _middleware = new AuthenticationMiddleware(_next, _factory.Object);
        var expected = _middleware.GetType().Name;

        // Act
        var actual = _middleware.MiddlewareName;

        // Assert
        Assert.False(_isNextCalled);
        Assert.NotNull(actual);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public async Task Should_call_next_middleware_if_route_is_not_authenticated()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithUpstreamHttpMethod([HttpMethods.Get])
            .WithAuthenticationOptions(new())
            .Build();
        GivenTheDownStreamRouteIs(route);

        // Act
        await WhenICallTheMiddleware(route.IsAuthenticated);

        // Assert
        ThenTheUserIsAuthenticated("The user is NOT authenticated");
    }

    [Fact]
    public async Task Should_call_next_middleware_if_route_is_using_options_method()
    {
        // Arrange
        GivenTheDownStreamRouteIs(new DownstreamRouteBuilder()
            .WithUpstreamHttpMethod([HttpMethods.Options])
            .WithAuthenticationOptions(new())
            .Build());
        GivenTheRequestIsUsingMethod(HttpMethods.Options);

        // Act
        await WhenICallTheMiddleware();

        // Assert
        ThenTheUserIsAuthenticated();
    }

    [Fact]
    [Trait("Feat", "740")] // https://github.com/ThreeMammals/Ocelot/issues/740
    [Trait("Feat", "1580")] // https://github.com/ThreeMammals/Ocelot/issues/1580
    [Trait("PR", "1870")] // https://github.com/ThreeMammals/Ocelot/pull/1870
    public async Task Should_challenge_the_failed_authentication_scheme()
    {
        // Arrange
        var options = new AuthenticationOptions(null, ["Test"]);
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(options)
            .WithUpstreamHttpMethod([HttpMethods.Get])
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheRequestIsUsingMethod(HttpMethods.Get);
        GivenTheAuthenticationIsFail();
        _authentication
            .Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), It.Is<string>(s => s.Equals("Test"))))
            .Returns(Task.FromResult(AuthenticateResult.Fail("The user is not authenticated.")));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), "Test", It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, AuthenticationProperties>((context, _, _) =>
                context.Response.Headers.WWWAuthenticate = Bearer)
            .Returns(Task.CompletedTask);

        // Act
        await WhenICallTheMiddleware();

        // Assert
        _authentication.Verify(
            a => a.ChallengeAsync(It.IsAny<HttpContext>(), "Test", It.IsAny<AuthenticationProperties>()),
            Times.Once);
        Assert.Equal(Bearer, _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }

    [Fact]
    [Trait("Feat", "740")] // https://github.com/ThreeMammals/Ocelot/issues/740
    [Trait("Feat", "1580")] // https://github.com/ThreeMammals/Ocelot/issues/1580
    [Trait("PR", "1870")] // https://github.com/ThreeMammals/Ocelot/pull/1870
    public async Task Should_call_next_middleware_if_route_is_using_several_options_authentication_providers()
    {
        // Arrange
        var multipleKeys = new string[] { string.Empty, "Fail", "Test" };
        var options = new AuthenticationOptions(null, multipleKeys);
        var methods = new List<string> { HttpMethods.Get };
        GivenTheDownStreamRouteIs(new DownstreamRouteBuilder()
            .WithAuthenticationOptions(options)
            .WithUpstreamHttpMethod(methods)
            .Build());
        GivenTheRequestIsUsingMethod(methods.First());
        GivenTheAuthenticationIsFail();
        GivenTheAuthenticationIsSuccess();
        GivenTheAuthenticationThrowsException();

        // Act
        await WhenICallTheMiddleware();

        // Assert
        ThenTheUserIsAuthenticated();
    }

    [Fact]
    [Trait("Feat", "740")] // https://github.com/ThreeMammals/Ocelot/issues/740
    [Trait("Feat", "1580")] // https://github.com/ThreeMammals/Ocelot/issues/1580
    [Trait("PR", "1870")] // https://github.com/ThreeMammals/Ocelot/pull/1870
    public async Task Should_provide_backward_compatibility_if_route_has_several_options_authentication_providers()
    {
        // Arrange
        FileAuthenticationOptions opts = new()
        {
            AuthenticationProviderKey = "Test",
            AuthenticationProviderKeys = new[] { string.Empty, "Fail", "Test" },
        };
        AuthenticationOptions options = new(opts);
        var methods = new List<string> { HttpMethods.Get };
        GivenTheDownStreamRouteIs(new DownstreamRouteBuilder()
            .WithAuthenticationOptions(options)
            .WithUpstreamHttpMethod(methods)
            .Build());
        GivenTheRequestIsUsingMethod(methods.First());
        GivenTheAuthenticationIsFail();
        GivenTheAuthenticationIsSuccess();
        GivenTheAuthenticationThrowsException();

        // Act
        await WhenICallTheMiddleware();

        // Assert
        ThenTheUserIsAuthenticated();
    }

    [Fact]
    [Trait("Feat", "740")] // https://github.com/ThreeMammals/Ocelot/issues/740
    [Trait("Feat", "1580")] // https://github.com/ThreeMammals/Ocelot/issues/1580
    [Trait("PR", "1870")] // https://github.com/ThreeMammals/Ocelot/pull/1870
    public async Task Should_not_call_next_middleware_and_return_no_result_if_all_multiple_keys_were_failed()
    {
        // Arrange
        var options = new AuthenticationOptions(null,
            new[] { string.Empty, "Fail", "Fail", "UnknownScheme" });
        var methods = new List<string> { HttpMethods.Get };
        GivenTheDownStreamRouteIs(new DownstreamRouteBuilder()
            .WithAuthenticationOptions(options)
            .WithUpstreamHttpMethod(methods)
            .Build());
        GivenTheRequestIsUsingMethod(methods.First());
        GivenTheAuthenticationIsFail();
        GivenTheAuthenticationIsSuccess();

        // Act
        await WhenICallTheMiddleware();

        // Assert
        ThenTheUserIsNotAuthenticated();
        Assert.False(_httpContext.User.Identity.IsAuthenticated);
        Assert.Single(_logWarningMessages);
        Assert.StartsWith("Client has NOT been authenticated for path", _logWarningMessages.First());
        Assert.IsType<UnauthenticatedError>(_httpContext.Items.Errors().First());
    }

    private void GivenHappyPath(bool isHappy = true, string userName = null)
    {
        var multipleKeys = new string[] { "Test" };
        var options = new AuthenticationOptions(null, multipleKeys);
        string[] methods = [HttpMethods.Get];
        GivenTheDownStreamRouteIs(new DownstreamRouteBuilder()
            .WithAuthenticationOptions(options)
            .WithUpstreamHttpMethod(methods)
            .Build());
        GivenTheRequestIsUsingMethod(methods[0]);
        GivenTheAuthenticationIsFail();
        GivenTheAuthenticationIsSuccess(isHappy, userName); // Identity.IsAuthenticated -> true by default
        GivenTheAuthenticationThrowsException();
    }

    [Fact]
    [Trait("Feat", "740")] // https://github.com/ThreeMammals/Ocelot/issues/740
    [Trait("Feat", "1580")] // https://github.com/ThreeMammals/Ocelot/issues/1580
    [Trait("PR", "1870")] // https://github.com/ThreeMammals/Ocelot/pull/1870
    public async Task Should_SetUnauthenticatedError_and_not_call_next_middleware_if_identity_IsNOT_authenticated()
    {
        // Arrange
        GivenHappyPath(false);// Identity.IsAuthenticated -> false

        // Act
        await WhenICallTheMiddleware();

        // Assert
        ThenTheUserIsNotAuthenticated();
        Assert.False(_isNextCalled);
        Assert.False(_httpContext.User.Identity.IsAuthenticated);
        Assert.Single(_logInformationMessages);
        Assert.Single(_logWarningMessages);
        Assert.Equal("Client has NOT been authenticated for path '' and pipeline error set. UnauthenticatedError: Request for authenticated route '' was unauthenticated!;", _logWarningMessages[0]);
        Assert.Single(_httpContext.Items.Errors());
        var e = _httpContext.Items.Errors()[0];
        Assert.IsType<UnauthenticatedError>(e);
        Assert.Equal("Request for authenticated route '' was unauthenticated!", e.Message);
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("Igor", 1)]
    [Trait("Feat", "740")] // https://github.com/ThreeMammals/Ocelot/issues/740
    [Trait("Feat", "1580")] // https://github.com/ThreeMammals/Ocelot/issues/1580
    [Trait("PR", "1870")] // https://github.com/ThreeMammals/Ocelot/pull/1870
    public async Task SetUnauthenticatedError(string userName, int index)
    {
        // Arrange
        var warnings = new string[]
        {
            "Client has NOT been authenticated for path '' and pipeline error set. UnauthenticatedError: Request for authenticated route '' was unauthenticated!;",
            "Client has NOT been authenticated for path '' and pipeline error set. UnauthenticatedError: Request for authenticated route '' by 'Igor' was unauthenticated!;",
        };
        var messages = new string[]
        {
            "Request for authenticated route '' was unauthenticated!",
            "Request for authenticated route '' by 'Igor' was unauthenticated!",
        };
        GivenHappyPath(false, userName);// Identity.IsAuthenticated -> false

        // Act
        await WhenICallTheMiddleware();

        // Assert
        ThenTheUserIsNotAuthenticated();
        Assert.False(_isNextCalled);
        Assert.Equal(warnings[index], _logWarningMessages[0]);
        var e = _httpContext.Items.Errors()[0];
        Assert.IsType<UnauthenticatedError>(e);
        Assert.Equal(messages[index], e.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [Trait("Feat", "740")] // https://github.com/ThreeMammals/Ocelot/issues/740
    [Trait("Feat", "1580")] // https://github.com/ThreeMammals/Ocelot/issues/1580
    [Trait("PR", "1870")] // https://github.com/ThreeMammals/Ocelot/pull/1870
    public async Task Should_not_call_next_middleware_and_return_no_result_if_providers_keys_are_empty(int keysCount)
    {
        // Arrange
        var emptyKeys = new string[keysCount];
        for (int i = 0; i < emptyKeys.Length; i++)
        {
            emptyKeys[i] = i % 2 == 0 ? null : string.Empty;
        }

        var optionsWithEmptyKeys = new AuthenticationOptions(null, emptyKeys);
        var methods = new List<string> { "Get" };
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(optionsWithEmptyKeys)
            .WithUpstreamHttpMethod(methods)
            .WithDownstreamPathTemplate("/" + TestName())
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheRequestIsUsingMethod(methods.First());

        // Act
        await WhenICallTheMiddleware(route.IsAuthenticated);

        // Assert
        ThenTheUserIsAuthenticated("The user is NOT authenticated");
        Assert.False(_httpContext.User.Identity.IsAuthenticated);
        Assert.Empty(_logWarningMessages);
        Assert.Single(_logInformationMessages);
        Assert.Equal("No authentication is required for the path '' in the route /Should_not_call_next_middleware_and_return_no_result_if_providers_keys_are_empty.", _logInformationMessages[0]);
        Assert.DoesNotContain(_httpContext.Items.Errors(), e => e.GetType() == typeof(UnauthenticatedError));
    }

    [Fact]
    [Trait("Feat", "740")] // https://github.com/ThreeMammals/Ocelot/issues/740
    [Trait("Feat", "1580")] // https://github.com/ThreeMammals/Ocelot/issues/1580
    [Trait("PR", "1870")] // https://github.com/ThreeMammals/Ocelot/pull/1870
    public async Task AuthenticateAsync_CatchException()
    {
        // Arrange
        GivenHappyPath(false);// Identity.IsAuthenticated -> false
        _authentication
            .Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<string>()))
            .Throws<HttpContext, string, InvalidOperationException>((ctx, scheme) => new("Bad auth scheme -> " + scheme));

        // Act
        await WhenICallTheMiddleware();

        // Assert
        ThenTheUserIsNotAuthenticated();
        Assert.False(_isNextCalled);
        Assert.False(_httpContext.User.Identity.IsAuthenticated);
        Assert.Equal(2, _logWarningMessages.Count);
        Assert.Equal("Unable to authenticate the client for route '?' using the Test authentication scheme due to error: Bad auth scheme -> Test", _logWarningMessages[0]);
        Assert.Equal("Client has NOT been authenticated for path '' and pipeline error set. UnauthenticatedError: Request for authenticated route '' was unauthenticated!;", _logWarningMessages[1]);
        var errors = _httpContext.Items.Errors();
        Assert.Equal(1, errors.Count);
        Assert.IsType<UnauthenticatedError>(errors[0]);
        Assert.Equal("Request for authenticated route '' was unauthenticated!", errors[0].Message);
    }

    #region PR 1387 -> https://github.com/ThreeMammals/Ocelot/pull/1387

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_reject_credentials_over_plain_http_when_required()
    {
        // Arrange
        var options = new AuthenticationOptions(null, [Bearer])
        {
            RequireHttps = true,
        };
        var route = new DownstreamRouteBuilder()
            .WithUpstreamHttpMethod([HttpMethods.Get])
            .WithAuthenticationOptions(options)
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheRequestIsUsingMethod(HttpMethods.Get);
        _httpContext.Request.Scheme = "http";
        _httpContext.Request.Headers.Append(HeaderNames.Authorization, $"{Bearer} secret");

        // Act
        await WhenICallTheMiddleware();

        // Assert
        Assert.False(_isNextCalled);
        Assert.IsType<SecurityError>(_httpContext.Items.Errors().Single());
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_store_missing_reason_for_no_authenticate_result()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, ["Test"]))
            .WithUpstreamHttpMethod([HttpMethods.Get])
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheRequestIsUsingMethod(HttpMethods.Get);
        _authentication
            .Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), "Test"))
            .Returns(Task.FromResult(AuthenticateResult.NoResult()));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), "Test", It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, AuthenticationProperties>((context, _, _) =>
                context.Response.Headers.WWWAuthenticate = "Test")
            .Returns(Task.CompletedTask);

        // Act
        await WhenICallTheMiddleware();

        // Assert
        Assert.Equal("Test", _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_challenge_all_failed_authentication_schemes()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, [Bearer, "Basic"]))
            .WithUpstreamHttpMethod([HttpMethods.Get])
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheRequestIsUsingMethod(HttpMethods.Get);
        _authentication
            .Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<string>()))
            .Returns(Task.FromResult(AuthenticateResult.Fail("No credentials")));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), Bearer, It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, AuthenticationProperties>((context, _, _) =>
                context.Response.Headers.Append(HeaderNames.WWWAuthenticate, $"{Bearer} realm=\"api\""))
            .Returns(Task.CompletedTask);
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), "Basic", It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, AuthenticationProperties>((context, _, _) =>
                context.Response.Headers.Append(HeaderNames.WWWAuthenticate, "Basic realm=\"api\""))
            .Returns(Task.CompletedTask);

        // Act
        await WhenICallTheMiddleware();

        // Assert
        var challenge = _httpContext.Response.Headers.WWWAuthenticate;
        Assert.Contains("Basic realm=\"api\"", challenge.ToArray());
        Assert.Contains($"{Bearer} realm=\"api\", error=\"invalid_token\"", challenge.ToArray());
        _authentication.Verify(
            a => a.ChallengeAsync(It.IsAny<HttpContext>(), Bearer, It.IsAny<AuthenticationProperties>()),
            Times.Once);
        _authentication.Verify(
            a => a.ChallengeAsync(It.IsAny<HttpContext>(), "Basic", It.IsAny<AuthenticationProperties>()),
            Times.Once);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_add_fallback_challenge_when_authentication_handler_does_not()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, [Bearer]))
            .WithUpstreamHttpMethod([HttpMethods.Get])
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheRequestIsUsingMethod(HttpMethods.Get);
        _authentication
            .Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), Bearer))
            .Returns(Task.FromResult(AuthenticateResult.Fail("No bearer token")));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), Bearer, It.IsAny<AuthenticationProperties>()))
            .Returns(Task.CompletedTask);

        // Act
        await WhenICallTheMiddleware();

        // Assert
        Assert.Equal("Bearer error=\"invalid_token\"", _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_configure_bearer_challenge_parameters()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, [Bearer])
            {
                BearerRealm = "api.ocelot.net",
                BearerErrorDescription = "The access token is invalid",
                BearerResourceMetadata = "https://api.ocelot.net/.well-known/oauth-protected-resource",
            })
            .WithUpstreamHttpMethod([HttpMethods.Get])
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheRequestIsUsingMethod(HttpMethods.Get);
        _authentication
            .Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), Bearer))
            .Returns(Task.FromResult(AuthenticateResult.Fail("Invalid bearer token")));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), Bearer, It.IsAny<AuthenticationProperties>()))
            .Returns(Task.CompletedTask);

        // Act
        await WhenICallTheMiddleware();

        // Assert
        Assert.Equal(
            "Bearer realm=\"api.ocelot.net\", error=\"invalid_token\", error_description=\"The access token is invalid\", resource_metadata=\"https://api.ocelot.net/.well-known/oauth-protected-resource\"",
            _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_challenge_from_single_scheme_property()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, ["Test"]))
            .Build();
        var status = AuthenticateResult.Fail(
            "No credentials",
            new AuthenticationProperties(new Dictionary<string, string>
            {
                ["AuthenticationScheme"] = "Test",
            }));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), "Test", It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, AuthenticationProperties>((context, _, _) =>
                context.Response.Headers.WWWAuthenticate = "Test")
            .Returns(Task.CompletedTask);
        var middleware = new TestableAuthenticationMiddleware(_next, _factory.Object);

        // Act
        await middleware.ChallengeAsync(_httpContext, route, status);

        // Assert
        Assert.Equal("Test", _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_not_challenge_when_no_scheme_is_available()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions())
            .Build();
        var middleware = new TestableAuthenticationMiddleware(_next, _factory.Object);

        // Act
        await middleware.ChallengeAsync(
            _httpContext,
            route,
            AuthenticateResult.Fail("No credentials"));

        // Assert
        Assert.Empty(_httpContext.Response.Headers.WWWAuthenticate.ToArray());
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [Trait("PR", "1387")]
    public async Task Should_check_require_https_credential_header_branches(
        bool requireHttps,
        bool hasAuthorization)
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, [Bearer])
            {
                RequireHttps = requireHttps,
            })
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheRequestIsUsingMethod(HttpMethods.Get);
        _httpContext.Request.Scheme = "http";
        if (hasAuthorization)
        {
            _httpContext.Request.Headers.Append(HeaderNames.Authorization, $"{Bearer} secret");
        }
        _authentication
            .Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), Bearer))
            .Returns(Task.FromResult(AuthenticateResult.Fail("No bearer token")));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), Bearer, It.IsAny<AuthenticationProperties>()))
            .Returns(Task.CompletedTask);

        // Act
        await WhenICallTheMiddleware();

        // Assert
        Assert.Equal(
            requireHttps && hasAuthorization,
            _httpContext.Items.Errors().Any(e => e is SecurityError));
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_reject_proxy_authorization_over_plain_http()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, [Bearer])
            {
                RequireHttps = true,
            })
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheRequestIsUsingMethod(HttpMethods.Get);
        _httpContext.Request.Scheme = "http";
        _httpContext.Request.Headers.Append("Proxy-Authorization", "Basic secret");

        // Act
        await WhenICallTheMiddleware();

        // Assert
        Assert.IsType<SecurityError>(_httpContext.Items.Errors().Single());
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task AuthenticateAsync_Should_handle_route_without_schemes()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions())
            .Build();
        var middleware = new TestableAuthenticationMiddleware(_next, _factory.Object);

        // Act
        var result = await middleware.AuthenticateAsync(_httpContext, route);

        // Assert
        Assert.False(result.Succeeded);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task ConfigureBearerChallenge_Should_handle_status_without_properties()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, [Bearer])
            {
                BearerRealm = "api.ocelot.net",
            })
            .Build();
        var middleware = new TestableAuthenticationMiddleware(_next, _factory.Object);
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), Bearer, It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, AuthenticationProperties>((context, _, _) =>
                context.Response.Headers.WWWAuthenticate = "Bearer realm=\"api.ocelot.net\"")
            .Returns(Task.CompletedTask);

        // Act
        await middleware.ChallengeAsync(
            _httpContext,
            route,
            AuthenticateResult.Fail("Invalid credentials"));

        // Assert
        Assert.Equal(
            $"{Bearer} realm=\"api.ocelot.net\"",
            _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_not_add_bearer_parameters_when_none_are_configured()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, [Bearer]))
            .Build();
        var status = AuthenticateResult.Fail(
            "Missing credentials",
            new AuthenticationProperties(new Dictionary<string, string>
            {
                ["AuthenticationSchemes"] = Bearer,
                ["AuthenticationFailureReason"] = "missing",
            }));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), Bearer, It.IsAny<AuthenticationProperties>()))
            .Returns(Task.CompletedTask);
        var middleware = new TestableAuthenticationMiddleware(_next, _factory.Object);

        // Act
        await middleware.ChallengeAsync(_httpContext, route, status);

        // Assert
        Assert.Equal(Bearer, _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_preserve_non_bearer_challenges_when_bearer_parameters_are_configured()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, [Bearer, "Basic"])
            {
                BearerRealm = "api.ocelot.net",
            })
            .Build();
        var status = AuthenticateResult.Fail(
            "Invalid credentials",
            new AuthenticationProperties(new Dictionary<string, string>
            {
                ["AuthenticationSchemes"] = "Basic",
                ["AuthenticationFailureReason"] = "invalid",
            }));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), "Basic", It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, AuthenticationProperties>((context, _, _) =>
                context.Response.Headers.Append(HeaderNames.WWWAuthenticate, "Basic realm=\"api\""))
            .Returns(Task.CompletedTask);
        var middleware = new TestableAuthenticationMiddleware(_next, _factory.Object);

        // Act
        await middleware.ChallengeAsync(_httpContext, route, status);

        // Assert
        Assert.Equal("Basic realm=\"api\"", _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_not_duplicate_existing_bearer_parameters()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, [Bearer])
            {
                BearerRealm = "api.ocelot.net",
            })
            .Build();
        var status = AuthenticateResult.Fail(
            "Invalid credentials",
            new AuthenticationProperties(new Dictionary<string, string>
            {
                ["AuthenticationSchemes"] = Bearer,
                ["AuthenticationFailureReason"] = "invalid",
            }));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), Bearer, It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, AuthenticationProperties>((context, _, _) =>
                context.Response.Headers.WWWAuthenticate = $"{Bearer} realm=\"api.ocelot.net\"")
            .Returns(Task.CompletedTask);
        var middleware = new TestableAuthenticationMiddleware(_next, _factory.Object);

        // Act
        await middleware.ChallengeAsync(_httpContext, route, status);

        // Assert
        Assert.Equal(
            $"{Bearer} realm=\"api.ocelot.net\", error=\"invalid_token\"",
            _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_escape_bearer_challenge_parameters()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(null, [Bearer])
            {
                BearerRealm = "api\\\"ocelot",
                BearerResourceMetadata = "https://api.ocelot.net/a\"b",
            })
            .Build();
        var status = AuthenticateResult.Fail(
            "Missing credentials",
            new AuthenticationProperties(new Dictionary<string, string>
            {
                ["AuthenticationSchemes"] = Bearer,
                ["AuthenticationFailureReason"] = "missing",
            }));
        _authentication
            .Setup(a => a.ChallengeAsync(It.IsAny<HttpContext>(), Bearer, It.IsAny<AuthenticationProperties>()))
            .Returns(Task.CompletedTask);
        var middleware = new TestableAuthenticationMiddleware(_next, _factory.Object);

        // Act
        await middleware.ChallengeAsync(_httpContext, route, status);

        // Assert
        Assert.Equal(
            $"{Bearer} realm=\"api\\\\\\\"ocelot\", resource_metadata=\"https://api.ocelot.net/a\\\"b\"",
            _httpContext.Response.Headers.WWWAuthenticate.ToString());
    }
    #endregion PR 1387

    private readonly List<string> _logInformationMessages = new();
    private readonly List<string> _logWarningMessages = new();

    private void GivenTheAuthenticationIsFail()
    {
        _authentication
            .Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), It.Is<string>(s => s.Equals("Fail"))))
            .Returns(Task.FromResult(AuthenticateResult.Fail("The user is not authenticated.")));
    }

    private void GivenTheAuthenticationIsSuccess(bool isAuthenticated = true, string userName = null)
    {
        var principal = new Mock<ClaimsPrincipal>();
        var identity = new Mock<IIdentity>();
        identity.Setup(i => i.IsAuthenticated).Returns(isAuthenticated);
        identity.Setup(i => i.Name).Returns(userName ?? string.Empty);
        principal.Setup(p => p.Identity).Returns(identity.Object);
        _authentication
            .Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), It.Is<string>(s => s.Equals("Test"))))
            .Returns(Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal.Object, "Test"))));
    }

    private void GivenTheAuthenticationThrowsException()
    {
        _authentication
            .Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), It.Is<string>(scheme => string.Empty.Equals(scheme))))
            .Throws(new InvalidOperationException("Authentication provider key is empty."));
    }

    private void GivenTheDownStreamRouteIs(DownstreamRoute downstreamRoute)
    {
        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private void GivenTheRequestIsUsingMethod(string method)
    {
        _httpContext.Request.Method = method;
    }

    private void ThenTheUserIsAuthenticated(string expected = null)
    {
        var content = _httpContext.Response.Body.AsString();
        Assert.Equal(expected ?? "The user is authenticated", content);
    }

    private void ThenTheUserIsNotAuthenticated(string expected = null)
    {
        var content = _httpContext.Response.Body.AsString();
        var errors = _httpContext.Items.Errors();

        Assert.Equal(expected ?? string.Empty, content);
        Assert.NotEmpty(errors);
    }

    private Task WhenICallTheMiddleware(bool isAuthenticated = true)
    {
        _isNextCalled = false;
        _next = (context) =>
        {
            _isNextCalled = true;
            var not = !isAuthenticated ? " NOT" : string.Empty;
            byte[] byteArray = Encoding.ASCII.GetBytes($"The user is{not} authenticated");
            var stream = new MemoryStream(byteArray);
            _httpContext.Response.Body = stream;
            return Task.CompletedTask;
        };
        _middleware = new AuthenticationMiddleware(_next, _factory.Object);
        return _middleware.Invoke(_httpContext);
    }

    [Theory]
    [Trait("PR", "2446")] // https://github.com/ThreeMammals/Ocelot/pull/2446
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    [Trait("Bug", "GHSA-3jpf-4rxj-6xx5")] // https://github.com/ThreeMammals/Ocelot/security/advisories/GHSA-3jpf-4rxj-6xx5
    [InlineData(null)]
    [InlineData("")]
    [InlineData("OPTIONS")]
    public async Task Should_call_next_middleware_if_options_request_is_forwarded_as_options(string downstreamMethod)
    {
        // Arrange
        GivenTheDownStreamRouteIs(new DownstreamRouteBuilder()
            .WithUpstreamHttpMethod([HttpMethods.Options])
            .WithDownStreamHttpMethod(downstreamMethod)
            .WithAuthenticationOptions(new(null, ["Fail"]))
            .Build());
        GivenTheRequestIsUsingMethod(HttpMethods.Options);
        GivenTheAuthenticationIsFail();

        // Act
        await WhenICallTheMiddleware();

        // Assert
        Assert.True(_isNextCalled);
        ThenTheUserIsAuthenticated();
        _authentication.Verify(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [Trait("PR", "2446")] // https://github.com/ThreeMammals/Ocelot/pull/2446
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    [Trait("Bug", "GHSA-3jpf-4rxj-6xx5")] // https://github.com/ThreeMammals/Ocelot/security/advisories/GHSA-3jpf-4rxj-6xx5
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Should_authenticate_options_request_if_route_transforms_method(string downstreamMethod)
    {
        // Arrange
        GivenTheDownStreamRouteIs(new DownstreamRouteBuilder()
            .WithUpstreamHttpMethod([HttpMethods.Options])
            .WithDownStreamHttpMethod(downstreamMethod)
            .WithAuthenticationOptions(new(null, ["Fail"]))
            .Build());
        GivenTheRequestIsUsingMethod(HttpMethods.Options);
        GivenTheAuthenticationIsFail();

        // Act
        await WhenICallTheMiddleware();

        // Assert
        Assert.False(_isNextCalled);
        ThenTheUserIsNotAuthenticated();
        Assert.IsType<UnauthenticatedError>(Assert.Single(_httpContext.Items.Errors()));
    }

    private sealed class TestableAuthenticationMiddleware : AuthenticationMiddleware
    {
        public TestableAuthenticationMiddleware(RequestDelegate next, IOcelotLoggerFactory loggerFactory)
            : base(next, loggerFactory)
        {
        }

        public new Task ChallengeAsync(
            HttpContext context,
            DownstreamRoute route,
            AuthenticateResult status)
            => base.ChallengeAsync(context, route, status);

        public new Task<AuthenticateResult> AuthenticateAsync(
            HttpContext context,
            DownstreamRoute route)
            => base.AuthenticateAsync(context, route);
    }
}
