using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Ocelot.Authorization;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamRouteFinder.Finder;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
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

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_restore_unauthenticated_challenge_values()
    {
        // Arrange
        var challenge = new StringValues(["Bearer", "Basic"]);
        _httpContext.Items.SetAuthChallenge(challenge);
        _httpContext.Items.SetError(new UnauthenticatedError("Unauthenticated"));
        _codeMapper.Setup(x => x.Map(It.IsAny<List<Error>>())).Returns(401);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _responder.Verify(
            x => x.SetAuthChallengeOnContext(
                _httpContext,
                It.Is<StringValues>(value => value.Count == 2 && value[0] == "Bearer" && value[1] == "Basic")),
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
                ["Bearer"]))
            .Build();
        _httpContext.Items.UpsertDownstreamRoute(route);
        _httpContext.Items.SetError(new ScopeNotAuthorizedError("Insufficient scope"));
        _codeMapper.Setup(x => x.Map(It.IsAny<List<Error>>())).Returns(403);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _responder.Verify(
            x => x.SetAuthChallengeOnContext(
                _httpContext,
                It.Is<StringValues>(value =>
                    value.Count == 1 &&
                    value[0] == "Bearer error=\"insufficient_scope\", scope=\"read:items write:items\"")),
            Times.Once);
    }
}
