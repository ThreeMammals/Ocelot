using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Ocelot.Authorization;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamRouteFinder.Finder;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.RateLimiting;
using Ocelot.Responder;

namespace Ocelot.UnitTests.Responder;

public class ResponderMiddlewareTests : UnitTest
{
    private readonly Mock<IHttpResponder> _responder;
    private readonly Mock<IErrorsToHttpStatusCodeMapper> _codeMapper;
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly ResponderMiddleware _middleware;
    private readonly RequestDelegate _next;
    private readonly DefaultHttpContext _httpContext;

    public ResponderMiddlewareTests()
    {
        _httpContext = new DefaultHttpContext();
        _responder = new Mock<IHttpResponder>();
        _codeMapper = new Mock<IErrorsToHttpStatusCodeMapper>();
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _loggerFactory.Setup(x => x.CreateLogger<ResponderMiddleware>()).Returns(_logger.Object);
        _next = context => Task.CompletedTask;
        _middleware = new ResponderMiddleware(_next, _responder.Object, _loggerFactory.Object, _codeMapper.Object);
    }

    [Fact]
    public async Task Should_not_return_any_errors()
    {
        // Arrange
        _httpContext.Items.UpsertDownstreamResponse(new DownstreamResponse(new HttpResponseMessage()));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _httpContext.Items.Errors().ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_return_any_errors()
    {
        // Arrange
        _httpContext.Items.UpsertDownstreamResponse(new DownstreamResponse(new HttpResponseMessage()));
        _httpContext.Items.SetError(new UnableToFindDownstreamRouteError("/path", HttpMethod.Get));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _httpContext.Items.Errors().Count.ShouldBe(1);
    }

    [Fact]
    public async Task Should_not_call_responder_when_null_downstream_response()
    {
        // Arrange
        this._responder.Reset();
        _httpContext.Items.UpsertDownstreamResponse(null);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _httpContext.Items.Errors().ShouldBeEmpty();
        _responder.VerifyNoOtherCalls();
    }

    #region PR 1387 -> https://github.com/ThreeMammals/Ocelot/pull/1387
    private const string Bearer = JwtBearerDefaults.AuthenticationScheme;

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_restore_unauthenticated_challenge_values()
    {
        // Arrange
        var challenge = new StringValues([Bearer, "Basic"]);
        _httpContext.Items.SetAuthChallenge(challenge);
        _httpContext.Items.SetError(new UnauthenticatedError("Unauthenticated"));
        _codeMapper.Setup(x => x.Map(It.IsAny<List<Error>>())).Returns(401);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _responder.Verify(
            x => x.SetAuthChallengeOnContext(_httpContext,
                It.Is<StringValues>(value => value.Count == 2 && value[0] == Bearer && value[1] == "Basic")),
            Times.Once);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_add_bearer_insufficient_scope_challenge()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(
                ["read:items", "write:items"],
                [Bearer]))
            .Build();
        _httpContext.Items.UpsertDownstreamRoute(route);
        _httpContext.Items.SetError(new ScopeNotAuthorizedError("Insufficient scope"));
        _codeMapper.Setup(x => x.Map(It.IsAny<List<Error>>())).Returns(403);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _responder.Verify(
            x => x.SetAuthChallengeOnContext(_httpContext,
                It.Is<StringValues>(value => value.Count == 1 && value[0] == "Bearer error=\"insufficient_scope\", scope=\"read:items write:items\"")),
            Times.Once);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_apply_quota_downstream_response()
    {
        // Arrange
        using var downstream = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        _httpContext.Items.UpsertDownstreamResponse(new DownstreamResponse(downstream));
        _httpContext.Items.SetError(new QuotaExceededError("Quota exceeded", 429));
        _codeMapper.Setup(x => x.Map(It.IsAny<List<Error>>())).Returns(429);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _responder.Verify(
            x => x.SetErrorResponseOnContext(_httpContext,
                It.Is<DownstreamResponse>(response => response.StatusCode == HttpStatusCode.TooManyRequests)),
            Times.Once);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_not_add_insufficient_scope_challenge_without_bearer_scheme()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new AuthenticationOptions(
                ["read:items"],
                ["Basic"]))
            .Build();
        _httpContext.Items.UpsertDownstreamRoute(route);
        _httpContext.Items.SetError(new ScopeNotAuthorizedError("Insufficient scope"));
        _codeMapper.Setup(x => x.Map(It.IsAny<List<Error>>())).Returns(403);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _responder.Verify(
            x => x.SetAuthChallengeOnContext(It.IsAny<HttpContext>(), It.IsAny<StringValues>()),
            Times.Never);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_not_add_insufficient_scope_challenge_without_required_scopes()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithAuthenticationOptions(new([], [Bearer]))
            .Build();
        _httpContext.Items.UpsertDownstreamRoute(route);
        _httpContext.Items.SetError(new ScopeNotAuthorizedError("Insufficient scope"));
        _codeMapper.Setup(x => x.Map(It.IsAny<List<Error>>())).Returns(403);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _responder.Verify(
            x => x.SetAuthChallengeOnContext(It.IsAny<HttpContext>(), It.IsAny<StringValues>()),
            Times.Never);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_not_add_insufficient_scope_challenge_without_route()
    {
        // Arrange
        _httpContext.Items.SetError(new ScopeNotAuthorizedError("Insufficient scope"));
        _codeMapper.Setup(x => x.Map(It.IsAny<List<Error>>())).Returns(403);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _responder.Verify(
            x => x.SetAuthChallengeOnContext(It.IsAny<HttpContext>(), It.IsAny<StringValues>()),
            Times.Never);
    }
    #endregion PR 1387
}
