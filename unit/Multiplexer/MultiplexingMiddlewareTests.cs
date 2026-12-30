using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using Moq.Protected;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.File;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Multiplexer;
using System.Net.Mime;
using System.Reflection;
using System.Security.Claims;
using System.Text;

namespace Ocelot.UnitTests.Multiplexer;

public class MultiplexingMiddlewareTests : UnitTest
{
    private const string Bearer = JwtBearerDefaults.AuthenticationScheme;

    private MultiplexingMiddleware _middleware;
    private Route _route;
    private int _count;
    private readonly DefaultHttpContext _httpContext;
    private readonly Mock<IResponseAggregatorFactory> factory;
    private readonly Mock<IResponseAggregator> aggregator;
    private readonly Mock<IOcelotLoggerFactory> loggerFactory;
    private readonly Mock<IOcelotLogger> logger;

    public MultiplexingMiddlewareTests()
    {
        _httpContext = new DefaultHttpContext();
        factory = new Mock<IResponseAggregatorFactory>();
        aggregator = new Mock<IResponseAggregator>();
        factory.Setup(x => x.Get(It.IsAny<Route>())).Returns(aggregator.Object);
        loggerFactory = new Mock<IOcelotLoggerFactory>();
        logger = new Mock<IOcelotLogger>();
        loggerFactory.Setup(x => x.CreateLogger<MultiplexingMiddleware>()).Returns(logger.Object);
        _middleware = new MultiplexingMiddleware(Next, loggerFactory.Object, factory.Object);
    }

    private Task Next(HttpContext context) => Task.FromResult(_count++);

    [Fact]
    public async Task Should_multiplex()
    {
        var route = GivenDefaultRoute(2);
        GivenTheFollowing(route);

        // Act
        await _middleware.Invoke(_httpContext);
        _count.ShouldBe(2);
    }

    [Fact]
    public async Task Should_not_multiplex()
    {
        var route = new Route(new DownstreamRouteBuilder().Build());
        GivenTheFollowing(route);

        // Act
        await _middleware.Invoke(_httpContext);
        _count.ShouldBe(1);
    }

    [Fact]
    [Trait("Bug", "1396")]
    public async Task CreateThreadContextAsync_CopyUser_ToTarget()
    {
        var route = new DownstreamRouteBuilder().Build();

        // Arrange
        GivenUser("test", "Copy", TestName());

        // Act
        var actual = await CreateThreadContextAsync(_httpContext, route);

        // Assert
        AssertUsers(actual);
    }

    private MethodInfo CreateThreadContextAsync()
        => _middleware.GetType().GetMethod(nameof(CreateThreadContextAsync), BindingFlags.NonPublic | BindingFlags.Instance);

    private Task<HttpContext> CreateThreadContextAsync(HttpContext source, DownstreamRoute route)
        => (Task<HttpContext>)CreateThreadContextAsync().Invoke(_middleware, [source, route]);

    [Fact]
    [Trait("PR", "1826")]
    public async Task CreateThreadContextAsync_CopyHeaders_ToTarget()
    {
        // Arrange
        var route = new DownstreamRouteBuilder().Build();
        _httpContext.Request.Headers.Append(TestName() + 1, "value1");
        _httpContext.Request.Headers.Append(TestName() + 2, "value2");

        // Act
        var target = await CreateThreadContextAsync(_httpContext, route);

        // Assert
        target.Request.Headers.TryGetValue(TestName() + 1, out var h1).ShouldBeTrue();
        Assert.Equal("value1", h1);
        target.Request.Headers.TryGetValue(TestName() + 2, out var h2).ShouldBeTrue();
        Assert.Equal("value2", h2);
    }

    [Fact]
    [Trait("Bug", "714")] // https://github.com/ThreeMammals/Ocelot/issues/714
    public async Task CreateThreadContextAsync_ShouldAllowMultipartFormToBeReadFromClonedBody()
    {
        // Arrange
        var route = new DownstreamRouteBuilder().Build();
        const string boundary = "----OcelotBoundary714";
        const string fieldName = "description";
        const string fieldValue = "issue-714";
        const string fileFieldName = "file";
        const string fileName = "test.txt";
        const string fileContent = "multipart-file-content";
        using var content = new MultipartFormDataContent(boundary);
        content.Add(new StringContent(fieldValue), fieldName);
        var fileBytes = Encoding.UTF8.GetBytes(fileContent);
        var filePart = new ByteArrayContent(fileBytes);
        filePart.Headers.ContentType = new(MediaTypeNames.Text.Plain);
        content.Add(filePart, fileFieldName, fileName);
        var bytes = await content.ReadAsByteArrayAsync(CancelMe);
        using var ms = new MemoryStream(bytes);
        _httpContext.Request.Body = ms;
        _httpContext.Request.ContentLength = bytes.Length;
        _httpContext.Request.ContentType = content.Headers.ContentType.ToString();
        _httpContext.Request.Method = HttpMethods.Post;

        // Act
        var actual = await CreateThreadContextAsync(_httpContext, route);
        var form = await actual.Request.ReadFormAsync(CancelMe);
        var file = form.Files.GetFile(fileFieldName);
        Assert.NotNull(file);

        // Assert
        Assert.Equal(fieldValue, form[fieldName]);
        Assert.Equal(fileFieldName, file.Name);
        Assert.Equal(fileName, file.FileName);
        using var reader = new StreamReader(file.OpenReadStream());
        Assert.Equal(fileContent, await reader.ReadToEndAsync(CancelMe));
    }

    [Fact]
    [Trait("Bug", "1396")]
    public async Task Invoke_ContextUser_ForwardedToDownstreamContext()
    {
        // Create
        HttpContext actualContext = null;
        _middleware = new MultiplexingMiddleware(NextMe, loggerFactory.Object, factory.Object);
        Task NextMe(HttpContext context)
        {
            actualContext = context;
            return Next(context);
        }

        // Arrange
        GivenUser("test", "Invoke", TestName());
        GivenTheFollowing(GivenDefaultRoute(2));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        _count.ShouldBe(2);
        AssertUsers(actualContext);
    }

    [Fact]
    [Trait("PR", "1826")]
    public async Task Should_Not_Copy_Context_If_One_Downstream_Route()
    {
        _middleware = new MultiplexingMiddleware(NextMe, loggerFactory.Object, factory.Object);
        Task NextMe(HttpContext context)
        {
            Assert.Equal(_httpContext, context);
            return Next(context);
        }

        // Arrange
        GivenUser("test", "Invoke", TestName());
        GivenTheFollowing(GivenDefaultRoute(1));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.Equal(1, _count);
    }

    [Fact]
    [Trait("PR", "1826")]
    public async Task Should_Call_ProcessSingleRoute_Once_If_One_Downstream_Route()
    {
        var mock = MockMiddlewareFactory(null, null);

        _middleware = mock.Object;

        // Arrange
        GivenUser("test", "Invoke", TestName());
        GivenTheFollowing(GivenDefaultRoute(1));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        mock.Protected().Verify<Task>("ProcessSingleRouteAsync", Times.Once(),
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<DownstreamRoute>());
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [Trait("PR", "1826")]
    public async Task Should_Not_Call_ProcessSingleRoute_If_More_Than_One_Downstream_Route(int routesCount)
    {
        var mock = MockMiddlewareFactory(null, null);

        // Arrange
        GivenUser("test", "Invoke", TestName());
        GivenTheFollowing(GivenDefaultRoute(routesCount));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        mock.Protected().Verify<Task>("ProcessSingleRouteAsync", Times.Never(),
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<DownstreamRoute>());
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [Trait("PR", "1826")]
    public async Task Should_Create_As_Many_Contexts_As_Routes_And_Map_Is_Called_Once(int routesCount)
    {
        var mock = MockMiddlewareFactory(routesCount, null);

        // Arrange
        GivenUser("test", "Invoke", TestName());
        GivenTheFollowing(GivenDefaultRoute(routesCount));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        mock.Protected().Verify<Task>(nameof(MapAsync), Times.Once(),
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<Route>(), ItExpr.Is<List<HttpContext>>(list => list.Count == routesCount));
    }

    [Fact]
    [Trait("PR", "1826")]
    public async Task Should_Not_Call_ProcessSingleRoute_Or_Map_If_No_Route()
    {
        var mock = MockMiddlewareFactory(null, null);

        // Arrange
        GivenUser("test", "Invoke", TestName());
        GivenTheFollowing(GivenDefaultRoute(0));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        mock.Protected().Verify<Task>("ProcessSingleRouteAsync", Times.Never(),
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<DownstreamRoute>());

        mock.Protected().Verify<Task>(nameof(MapAsync), Times.Never(),
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<Route>(), ItExpr.IsAny<List<HttpContext>>());
    }

    [Theory]
    [Trait("Bug", "2039")]
    [InlineData(1)] // Times.Never()
    [InlineData(2)] // Times.Exactly(2)
    [InlineData(3)] // Times.Exactly(3)
    [InlineData(4)] // Times.Exactly(4)
    public async Task Should_Call_CloneRequestBodyAsync_Each_Time_Per_Requests(int numberOfRoutes)
    {
        // Arrange
        var mock = MockMiddlewareFactory(null, null);
        GivenUser("test", "Invoke", TestName());
        GivenTheFollowing(GivenDefaultRoute(numberOfRoutes));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        mock.Protected().Verify<Task<Stream>>(nameof(CloneRequestBodyAsync),
            numberOfRoutes > 1 ? Times.Exactly(numberOfRoutes) : Times.Never(),
            ItExpr.IsAny<HttpRequest>(), ItExpr.IsAny<DownstreamRoute>(), ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    [Trait("PR", "1826")]
    public async Task If_Using_3_Routes_WithAggregator_ProcessSingleRoute_Is_Never_Called_Map_Once_And_Pipeline_3_Times()
    {
        var mock = MockMiddlewareFactory(null, AggregateRequestDelegateFactory());

        // Arrange
        GivenUser("test", "Invoke", TestName());
        GivenTheFollowing(GivenRoutesWithAggregator());

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        mock.Protected().Verify<Task>("ProcessSingleRouteAsync", Times.Never(),
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<DownstreamRoute>());
        mock.Protected().Verify<Task>(nameof(MapAsync), Times.Once(),
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<Route>(), ItExpr.IsAny<List<HttpContext>>());
        Assert.Equal(3, _count);
    }

    [Fact]
    [Trait("PR", "1826")]
    [Trait("PR", "2328")]
    public async Task Invoke_When_ProcessRoutesWithRouteKeysAsync_ReturnedEmptyList_ShouldEarlyExitWithoutMultiplexing()
    {
        // Arrange
        var mock = MockMiddlewareFactory(null, UsersResponder);
        var route = new Route
        {
            DownstreamRoute =
            [
                new DownstreamRouteBuilder().WithKey("comments").Build(),
                new DownstreamRouteBuilder().WithKey("user").Build()
            ],
            DownstreamRouteConfig =
            [
                new("invalid", "$[*].userId", "userId")
            ],
            Aggregator = "TestAggregator",
        };
        GivenTheFollowing(route);

        HttpContext[] empty = [];
        mock.Protected()
            .Setup<Task<HttpContext[]>>("ProcessRoutesWithRouteKeysAsync",
                ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<IEnumerable<DownstreamRoute>>(), ItExpr.IsAny<IReadOnlyCollection<AggregateRouteConfig>>(), ItExpr.IsAny<HttpContext>())
            .ReturnsAsync(empty);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.Equal(1, _count); // Next was called (no multiplexing)
        mock.Protected().Verify<Task>(nameof(MapAsync), Times.Never(), // MapResponsesAsync was not called
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<Route>(), ItExpr.IsAny<List<HttpContext>>());
    }

    [Fact]
    [Trait("PR", "1826")]
    [Trait("PR", "2328")]
    public async Task Invoke_When_Invalid_ComplexAggKey_ProcessRoutesWithRouteKeysAsync_Should_Call_Users_Twice_And_MapTheirResponses()
    {
        // Arrange
        var mock = MockMiddlewareFactory(null, UsersResponder);
        var route = new Route
        {
            DownstreamRoute =
            [
                new DownstreamRouteBuilder().WithKey("comments").Build(),
                new DownstreamRouteBuilder().WithKey("user").Build()
            ],
            DownstreamRouteConfig =
            [
                new("invalid", "$[*].userId", "userId")
            ],
            Aggregator = "TestAggregator",
        };
        GivenTheFollowing(route);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.Equal(2, _count); // 2 calls of UsersResponder
        mock.Protected().Verify<Task>(nameof(MapAsync), Times.Once(), // MapResponsesAsync was called
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<Route>(), ItExpr.IsAny<List<HttpContext>>());
    }

    private Task UsersResponder(HttpContext context)
    {
        var json = @"[{""userId"":1},{""userId"":2}]";
        context.Items.Add("DownstreamResponse",
            new DownstreamResponse(new StringContent(json, Encoding.UTF8, MediaTypeNames.Application.Json),
                HttpStatusCode.OK, new List<Header>(), "test"));
        if (!context.Items.ContainsKey("TemplatePlaceholderNameAndValues"))
            context.Items.Add("TemplatePlaceholderNameAndValues", new List<PlaceholderNameAndValue>());
        _count++;
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Bug", "2248")]
    [Trait("PR", "2328")]
    public async Task Should_expand_jsonpath_array_into_multiple_parameterized_calls()
    {
        // Arrange
        var mock = MockMiddlewareFactory(null, UsersResponder);
        var route = new Route
        {
            DownstreamRoute =
            [
                new DownstreamRouteBuilder().WithKey("comments").Build(),
                new DownstreamRouteBuilder().WithKey("user").Build()
            ],
            DownstreamRouteConfig =
            [
                new("user", "$[*].userId", "userId")
            ],
            Aggregator = "TestAggregator",
        };
        GivenTheFollowing(route);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.Equal(3, _count);
        mock.Protected().Verify<Task>(nameof(MapAsync), Times.Once(),
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<Route>(), ItExpr.Is<List<HttpContext>>(list => list.Count == 3));
    }

    [Fact]
    [Trait("Bug", "2248")]
    [Trait("PR", "2328")]
    public async Task Should_verify_each_context_has_aggregate_key()
    {
        // Arrange
        var route = GivenRoutesWithAggregator();
        GivenTheFollowing(route);
        _middleware = new MultiplexingMiddleware(AggregateRequestDelegateFactory(), loggerFactory.Object, factory.Object);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.Equal(3, _count);
        aggregator.Verify(
            a => a.Aggregate(It.IsAny<Route>(), It.IsAny<HttpContext>(), It.IsAny<List<HttpContext>>()),
            Times.Once());
    }

    [Fact]
    [Trait("PR", "1826")]
    [Trait("PR", "2328")]
    public async Task MapAsync_Should_Return_CompletedTask_When_Only_One_DownstreamRoute()
    {
        // Arrange
        var route = GivenDefaultRoute(1); // 1 downstream route
        var contexts = new List<HttpContext> { new DefaultHttpContext() };

        // Act
        var actual = MapAsync(_httpContext, route, contexts);

        // Assert
        Assert.True(actual.IsCompleted);
        Assert.Same(Task.CompletedTask, actual);
    }

    [Fact]
    [Trait("PR", "1389")]
    public async Task Invoke_When_WebSocket_Request_With_Multiple_Routes_Should_Process_Single_Route_Only()
    {
        // Arrange
        var mock = MockMiddlewareFactory(null, null);
        var route = new Route
        {
            DownstreamRoute = [
                new DownstreamRouteBuilder().WithKey("comments").Build(),
                new DownstreamRouteBuilder().WithKey("user").Build()
            ],
            DownstreamRouteConfig = [
                new("user", "$[*].userId", "userId")
            ],
            Aggregator = "TestAggregator",
        };
        var webSocketManager = new Mock<WebSocketManager>();
        webSocketManager.Setup(x => x.IsWebSocketRequest).Returns(true);
        var items = new Dictionary<object, object>();
        items.UpsertRoute(route);
        var httpContext = new Mock<HttpContext>();
        httpContext.Setup(x => x.WebSockets).Returns(webSocketManager.Object);
        httpContext.Setup(x => x.Items).Returns(items);

        // Act
        await _middleware.Invoke(httpContext.Object);

        // Assert - only the first downstream route is processed, route keys are not used
        mock.Protected().Verify("ProcessSingleRouteAsync", Times.Once(),
            ItExpr.IsAny<HttpContext>(), ItExpr.Is<DownstreamRoute>(r => r == route.DownstreamRoute[0]));
        mock.Protected().Verify<Task<HttpContext[]>>("ProcessRoutesWithRouteKeysAsync", Times.Never(),
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<IEnumerable<DownstreamRoute>>(), ItExpr.IsAny<IReadOnlyCollection<AggregateRouteConfig>>(), ItExpr.IsAny<HttpContext>());
        mock.Protected().Verify<Task>(nameof(MapAsync), Times.Never(),
            ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<Route>(), ItExpr.IsAny<List<HttpContext>>());
    }

    [Theory]
    [Trait("PR", "1826")]
    [Trait("PR", "2328")]
    [InlineData(0, 2)]   // contexts.Count == 0 → no loop iterations
    [InlineData(2, 0)]   // DownstreamRouteConfig.Count == 0 → skip if
    [InlineData(2, 3)]   // contexts < config → loop runs 2 times
    [InlineData(3, 2)]   // contexts > config → loop runs 2 times (short-circuit on i < config.Count)
    public async Task MapAsync_Should_Set_AggregateKeys_Correctly_For_Different_Counts(int contextsCount, int configCount)
    {
        // Arrange
        var from = GivenRoutesWithAggregator(); // base with config
        var route = new Route()
        {
            DownstreamRoute = [.. from.DownstreamRoute],
            DownstreamRouteConfig = [.. Enumerable.Range(0, configCount)
                .Select(i => new AggregateRouteConfig($"key{i}", "$[*].id", $"param{i}"))
            ],
            Aggregator = from.Aggregator,
        };
        var contexts = Enumerable.Range(0, contextsCount)
            .Select(_ => new DefaultHttpContext() as HttpContext)
            .ToList();

        // Act
        var actual = MapAsync(_httpContext, route, contexts);

        // Assert - verify keys were set where expected
        Assert.NotNull(actual);
        for (int i = 0; i < Math.Min(contextsCount, configCount); i++)
        {
            contexts[i].Items[MultiplexingMiddleware.CurrentAggregateRouteKeyItem].ShouldBe($"key{i}");
        }
    }

    [Fact]
    [Trait("PR", "1389")]
    public async Task CloneRequestBodyAsync_When_Stream_Position_Not_Zero_Should_Return_Original_Body()
    {
        // Arrange
        var route = new DownstreamRouteBuilder().Build();
        var context = new DefaultHttpContext();
        
        var bodyContent = "test content";
        var originalStream = new MemoryStream(Encoding.UTF8.GetBytes(bodyContent))
        {
            Position = 5 // Position is not 0
        };
        context.Request.Body = originalStream;
        context.Request.ContentLength = bodyContent.Length;

        // Act
        var actual = await CloneRequestBodyAsync(context.Request, route, CancelMe);

        // Assert
        Assert.Same(originalStream, actual); // Should return the same stream
        var expectedMessage = $"Aggregation does not support body copy without stream in initial position 0 for the route {route.Name()}.";
        logger.Verify(x => x.LogWarning(It.Is<Func<string>>(f => f() == expectedMessage)), Times.Once);
        logger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.Never);
    }

    [Fact]
    [Trait("PR", "1389")]
    public async Task CloneRequestBodyAsync_When_ContentLength_Is_Not_Null_Should_Copy_Body()
    {
        // Arrange
        var route = new DownstreamRouteBuilder().Build();
        var context = new DefaultHttpContext();

        var bodyContent = "test content";
        var originalStream = new MemoryStream(Encoding.UTF8.GetBytes(bodyContent))
        {
            Position = 0
        };
        context.Request.Body = originalStream;
        context.Request.ContentLength = bodyContent.Length;

        // Act
        var actual = await CloneRequestBodyAsync(context.Request, route, CancelMe);

        // Assert
        Assert.NotNull(actual);
        Assert.IsType<MemoryStream>(actual);
        Assert.Equal(0, actual.Position); // Position should be reset to 0
        Assert.Equal(0, originalStream.Position); // Original stream position should also be 0

        // Verify content was copied
        actual.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(actual);
        var content = await reader.ReadToEndAsync(CancelMe);
        Assert.Equal(bodyContent, content);
        logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Never);
        logger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.Never);
    }

    [Fact]
    [Trait("PR", "1389")]
    public async Task CloneRequestBodyAsync_When_ContentLength_Is_Null_Should_Return_Empty_Memory_Stream()
    {
        // Arrange
        var route = new DownstreamRouteBuilder().Build();
        var context = new DefaultHttpContext();
        
        var bodyContent = "test content";
        var originalStream = new MemoryStream(Encoding.UTF8.GetBytes(bodyContent))
        {
            Position = 0
        };
        context.Request.Body = originalStream;
        context.Request.ContentLength = null; // ContentLength is null
        
        // Act
        var actual = await CloneRequestBodyAsync(context.Request, route, CancelMe);

        // Assert
        Assert.NotNull(actual);
        Assert.IsType<MemoryStream>(actual);
        Assert.Equal(0, actual.Length); // Should be empty (not copied)
        var expectedMessage = $"Aggregation does not support body copy without Content-Length header, skipping body copy for the route {route.Name()}.";
        logger.Verify(x => x.LogInformation(It.Is<Func<string>>(f => f() == expectedMessage)), Times.Once);
        logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Never);
    }

    #region PR 1387 -> https://github.com/ThreeMammals/Ocelot/pull/1387

    [Fact]
    [Trait("PR", "1387")]
    public async Task Invoke_CopiesAuthChallengeToDownstreamContexts()
    {
        // Arrange
        var challenge = new StringValues([Bearer, "Basic"]);
        _httpContext.Items.SetAuthChallenge(challenge);
        HttpContext actualContext = null;
        _middleware = new MultiplexingMiddleware(NextMe, loggerFactory.Object, factory.Object);
        Task NextMe(HttpContext context)
        {
            actualContext = context;
            return Next(context);
        }
        GivenTheFollowing(GivenDefaultRoute(2));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        Assert.Equal(challenge, actualContext.Items.AuthChallenge());
    }

    [Fact]
    [Trait("PR", "1387")]
    public void ReadAuthenticationChallenge_ReturnsAllChallengeSources()
    {
        // Arrange
        var challenge = new StringValues([Bearer, "Basic"]);
        _httpContext.Items.SetAuthChallenge(challenge);
        _httpContext.Response.Headers.Append(HeaderNames.WWWAuthenticate, "Negotiate");
        _httpContext.Items.UpsertDownstreamResponse(
            new DownstreamResponse(
                new HttpResponseMessage(HttpStatusCode.Unauthorized)
                {
                    Headers = { { HeaderNames.WWWAuthenticate, "Digest" } },
                }));

        // Act
        var actual = ReadAuthenticationChallenge(_httpContext);

        // Assert
        Assert.Equal([Bearer, "Basic", "Digest", "Negotiate"], actual.ToArray());
    }

    [Fact]
    [Trait("PR", "1387")]
    public void ReadAuthenticationChallenge_ReturnsContextHeaderWhenItemIsEmpty()
    {
        // Arrange
        _httpContext.Response.Headers.Append(
            HeaderNames.WWWAuthenticate,
            $"{Bearer} error=\"invalid_token\"");

        // Act
        var actual = ReadAuthenticationChallenge(_httpContext);

        // Assert
        Assert.Equal($"{Bearer} error=\"invalid_token\"", actual.ToString());
    }

    [Fact]
    [Trait("PR", "1387")]
    public void ReadAuthenticationChallenge_ReturnsDownstreamHeaderWhenOtherSourcesAreEmpty()
    {
        // Arrange
        _httpContext.Items.UpsertDownstreamResponse(
            new DownstreamResponse(
                new HttpResponseMessage(HttpStatusCode.Unauthorized)
                {
                    Headers = { { HeaderNames.WWWAuthenticate, $"{Bearer} error=\"invalid_token\"" } },
                }));

        // Act
        var actual = ReadAuthenticationChallenge(_httpContext);

        // Assert
        Assert.Equal($"{Bearer} error=\"invalid_token\"", actual.ToString());
    }

    [Fact]
    [Trait("PR", "1387")]
    public void ReadAuthenticationChallenge_ReturnsEmptyWithoutResponseOrHeader()
    {
        // Arrange, Act
        var actual = ReadAuthenticationChallenge(_httpContext);

        // Assert
        Assert.Equal(StringValues.Empty, actual);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task MapAsync_CopiesDistinctChallengesToOriginalResponse()
    {
        // Arrange
        var route = GivenDefaultRoute(2);
        var first = new DefaultHttpContext();
        first.Response.Headers.Append(HeaderNames.WWWAuthenticate, Bearer);
        var second = new DefaultHttpContext();
        second.Response.Headers.Append(HeaderNames.WWWAuthenticate, "Basic");
        _httpContext.Response.Headers.Append(HeaderNames.WWWAuthenticate, Bearer);

        // Act
        await MapAsync(_httpContext, route, [first, second]);

        // Assert
        Assert.Equal([Bearer, "Basic"], _httpContext.Response.Headers.WWWAuthenticate.ToArray());
    }

    private MethodInfo ReadAuthenticationChallenge() => _middleware.GetType().GetMethod(nameof(ReadAuthenticationChallenge), BindingFlags.NonPublic | BindingFlags.Instance);
    private StringValues ReadAuthenticationChallenge(HttpContext context)
        => (StringValues)ReadAuthenticationChallenge().Invoke(_middleware, [context]);
    #endregion PR 1387

    private MethodInfo MapAsync() => _middleware.GetType().GetMethod(nameof(MapAsync), BindingFlags.NonPublic | BindingFlags.Instance);
    private Task MapAsync(HttpContext context, Route route, List<HttpContext> contexts)
        => (Task)MapAsync().Invoke(_middleware, [context, route, contexts]);

    private MethodInfo CloneRequestBodyAsync() => _middleware.GetType().GetMethod(nameof(CloneRequestBodyAsync), BindingFlags.NonPublic | BindingFlags.Instance);
    private Task<Stream> CloneRequestBodyAsync(HttpRequest request, DownstreamRoute route, CancellationToken aborted)
        => (Task<Stream>)CloneRequestBodyAsync().Invoke(_middleware, [request, route, aborted]);

    private RequestDelegate AggregateRequestDelegateFactory()
    {
        return context =>
        {
            var responseContent = @"[{""id"":1,""writerId"":1,""postId"":2,""text"":""text1""},{""id"":2,""writerId"":1,""postId"":2,""text"":""text2""}]";
            context.Items.Add("DownstreamResponse", new DownstreamResponse(new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json), HttpStatusCode.OK, new List<Header>(), "test"));

            if (!context.Items.ContainsKey("TemplatePlaceholderNameAndValues"))
            {
                context.Items.Add("TemplatePlaceholderNameAndValues", new List<PlaceholderNameAndValue>());
            }

            _count++;
            return Task.CompletedTask;
        };
    }

    private Mock<MultiplexingMiddleware> MockMiddlewareFactory(int? downstreamRoutesCount, RequestDelegate requestDelegate)
    {
        requestDelegate ??= Next;
        var mock = new Mock<MultiplexingMiddleware>(requestDelegate, loggerFactory.Object, factory.Object) { CallBase = true };
        mock.Protected().Setup<Task>(nameof(MapAsync), ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<Route>(),
            downstreamRoutesCount == null ? ItExpr.IsAny<List<HttpContext>>() : ItExpr.Is<List<HttpContext>>(list => list.Count == downstreamRoutesCount))
            .Returns(Task.CompletedTask).Verifiable();
        mock.Protected().Setup<Task>("ProcessSingleRouteAsync", ItExpr.IsAny<HttpContext>(), ItExpr.IsAny<DownstreamRoute>())
            .Returns(Task.CompletedTask).Verifiable();
        _middleware = mock.Object;
        return mock;
    }

    private void GivenUser(string authentication, string name, string role)
    {
        var user = new ClaimsPrincipal();
        user.AddIdentity(new(authentication, name, role));
        _httpContext.User = user;
    }

    private void AssertUsers(HttpContext actual)
    {
        Assert.NotNull(actual);
        Assert.Same(_httpContext.User, actual.User);
        Assert.NotNull(actual.User.Identity);
        var identity = _httpContext.User.Identity as ClaimsIdentity;
        var actualIdentity = actual.User.Identity as ClaimsIdentity;
        Assert.Equal(identity.AuthenticationType, actualIdentity.AuthenticationType);
        Assert.Equal(identity.NameClaimType, actualIdentity.NameClaimType);
        Assert.Equal(identity.RoleClaimType, actualIdentity.RoleClaimType);
    }

    private static Route GivenDefaultRoute(int count)
    {
        var r = new Route();
        for (var i = 0; i < count; i++)
        {
            r.DownstreamRoute.Add(new DownstreamRouteBuilder().Build());
        }

        return r;
    }

    private static Route GivenRoutesWithAggregator()
    {
        var route1 = new DownstreamRouteBuilder().WithKey("Comments").Build();
        var route2 = new DownstreamRouteBuilder().WithKey("UserDetails").Build();
        var route3 = new DownstreamRouteBuilder().WithKey("PostDetails").Build();

        return new Route()
        {
            DownstreamRoute = [route1, route2, route3],
            DownstreamRouteConfig = [
                new("UserDetails", "$[*].writerId", "userId"),
                new("PostDetails", "$[*].postId", "postId"),
            ],
            Aggregator = "TestAggregator",
        };
    }

    private void GivenTheFollowing(Route route)
    {
        _route = route;
        _httpContext.Items.UpsertRoute(_route);
    }
}
