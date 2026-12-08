using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Ocelot.Cache;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.Requester;
using System.Net.Mime;

namespace Ocelot.UnitTests.Cache;

public class OutputCacheMiddlewareTests : UnitTest
{
    private readonly Mock<IOcelotCache<CachedResponse>> _cache = new();
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory = new();
    private readonly Mock<IOcelotLogger> _logger = new();
    private readonly Mock<ICacheKeyGenerator> _cacheGenerator = new();
    private OutputCacheMiddleware _middleware;
    private RequestDelegate _next;
    private readonly ICacheKeyGenerator _cacheKeyGenerator;
    private CachedResponse _response;
    private readonly DefaultHttpContext _httpContext;
    Func<string> _message;

    public OutputCacheMiddlewareTests()
    {
        _httpContext = new DefaultHttpContext();
        _cacheKeyGenerator = new DefaultCacheKeyGenerator();
        _loggerFactory.Setup(x => x.CreateLogger<OutputCacheMiddleware>()).Returns(_logger.Object);
        _logger.Setup(x => x.LogDebug(It.IsAny<Func<string>>()))
            .Callback<Func<string>>(m => _message = m);
        _cacheGenerator.Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .Returns<DownstreamRequest, DownstreamRoute>((req, rou) => _cacheKeyGenerator.GenerateRequestCacheKey(req, rou));
        _next = context => Task.CompletedTask;
        _httpContext.Items.UpsertDownstreamRequest(new DownstreamRequest(new HttpRequestMessage(HttpMethod.Get, "https://some.url/blah?abcd=123")));
    }

    [Fact]
    public async Task Should_returned_cached_item_when_it_is_in_cache()
    {
        // Arrange
        var headers = new Dictionary<string, IEnumerable<string>>
        {
            { "test", new List<string> { "test" } },
        };
        var contentHeaders = new Dictionary<string, IEnumerable<string>>
        {
            { HeaderNames.ContentType, new List<string> { MediaTypeNames.Application.Json } },
        };
        var cachedResponse = new CachedResponse(HttpStatusCode.OK, headers, string.Empty, contentHeaders, "some reason");
        GivenThereIsACachedResponse(cachedResponse);
        GivenTheDownstreamRouteIs();

        // Act
        await WhenICallTheMiddlewareAsync();

        // Assert
        ThenTheCacheGetIsCalledCorrectly();
    }

    [Fact]
    public async Task Should_returned_cached_item_when_it_is_in_cache_expires_header()
    {
        // Arrange
        var contentHeaders = new Dictionary<string, IEnumerable<string>>
        {
            { "Expires", new List<string> { "-1" } },
        };
        var cachedResponse = new CachedResponse(HttpStatusCode.OK, new Dictionary<string, IEnumerable<string>>(), string.Empty, contentHeaders, "some reason");
        GivenThereIsACachedResponse(cachedResponse);
        GivenTheDownstreamRouteIs();

        // Act
        await WhenICallTheMiddlewareAsync();

        // Assert
        ThenTheCacheGetIsCalledCorrectly();
    }

    [Fact]
    public async Task Should_continue_with_pipeline_and_cache_response()
    {
        // Arrange
        GivenResponseIsNotCached(new HttpResponseMessage());
        GivenTheDownstreamRouteIs();

        // Act
        await WhenICallTheMiddlewareAsync();

        // Assert
        ThenTheCacheAddIsCalled();
    }

    [Fact]
    public async Task Should_not_use_cache()
    {
        // Arrange
        GivenResponseIsNotCached(new HttpResponseMessage());
        GivenTheDownstreamRouteIs(new CacheOptions(0, null, null, null));

        // Act
        await WhenICallTheMiddlewareAsync();

        // Assert
        _cacheGenerator.Verify(
            x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_not_add_to_cache_when_errors()
    {
        // Arrange
        GivenResponseIsNotCached(new HttpResponseMessage());
        GivenTheDownstreamRouteIs();
        _next = static context =>
        {
            context.Items.UpsertErrors([new RequestCanceledError("Bla-bla message")]);
            return Task.CompletedTask;
        };

        // Act
        await WhenICallTheMiddlewareAsync();

        // Assert
        ThenTheCacheAddIsCalled(Times.Never);
        ThenTheMessageIs("There was a pipeline error for the 'GET-https://some.url/blah?abcd=123' key.");
    }

    [Fact]
    public async Task CreateHttpResponseMessage_CachedIsNull()
    {
        // Arrange
        CachedResponse cached = null;
        GivenThereIsACachedResponse(cached);
        GivenResponseIsNotCached(new HttpResponseMessage(HttpStatusCode.OK));
        GivenTheDownstreamRouteIs();

        // Act
        await WhenICallTheMiddlewareAsync();

        // Assert
        ThenTheCacheGetIsCalledCorrectly();
    }

    [Fact]
    public async Task Should_restore_cached_response_with_body_and_headers()
    {
        // Arrange
        var contentHeaders = new Dictionary<string, IEnumerable<string>>
        {
            { HeaderNames.ContentType, [MediaTypeNames.Text.Plain] },
        };
        var headers = new Dictionary<string, IEnumerable<string>>
        {
            { "X-Cached", ["true"] },
        };
        var cachedResponse = new CachedResponse(
            HttpStatusCode.Accepted,
            headers,
            Convert.ToBase64String("cached body"u8.ToArray()),
            contentHeaders,
            "Accepted");
        GivenThereIsACachedResponse(cachedResponse);
        GivenTheDownstreamRouteIs();

        // Act
        await WhenICallTheMiddlewareAsync();

        // Assert
        var response = _httpContext.Items.DownstreamResponse();
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal("Accepted", response.ReasonPhrase);
        Assert.Contains(response.Headers, h => h.Key == "X-Cached" && h.Values.Single() == "true");
    }

    [Fact]
    public async Task Should_not_add_cache_when_status_is_not_cacheable()
    {
        // Arrange
        GivenResponseIsNotCached(new HttpResponseMessage(HttpStatusCode.OK));
        GivenTheDownstreamRouteIs();
        _middleware = new NotCacheableOutputCacheMiddleware(
            _next, _loggerFactory.Object, _cache.Object, _cacheGenerator.Object);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheCacheAddIsCalled(Times.Never);
        ThenTheMessageIs("HTTP request failed: could not create cache for the 'GET-https://some.url/blah?abcd=123' key.");
    }

    [Fact]
    public async Task CreateCachedResponse_should_return_null_for_null_response()
    {
        // Arrange
        var middleware = new TestableOutputCacheMiddleware(
            _next, _loggerFactory.Object, _cache.Object, _cacheGenerator.Object);

        // Act
        var actual = await middleware.CreateCachedResponseAsync(null);

        // Assert
        Assert.Null(actual);
    }

    [Fact]
    public async Task CreateCachedResponse_should_include_headers_and_content()
    {
        // Arrange
        var middleware = new TestableOutputCacheMiddleware(
            _next, _loggerFactory.Object, _cache.Object, _cacheGenerator.Object);
        var message = new HttpResponseMessage(HttpStatusCode.Created)
        {
            ReasonPhrase = "Created",
            Content = new StringContent("created body"),
        };
        message.Headers.Add("X-Response", "yes");

        // Act
        var cached = await middleware.CreateCachedResponseAsync(new DownstreamResponse(message));

        // Assert
        Assert.Equal(HttpStatusCode.Created, cached.StatusCode);
        Assert.Equal("Created", cached.ReasonPhrase);
        Assert.Equal(Convert.ToBase64String("created body"u8.ToArray()), cached.Body);
        Assert.Contains(cached.Headers, h => h.Key == "X-Response");
        Assert.Contains(cached.ContentHeaders, h => h.Key == HeaderNames.ContentType);
    }

    [Fact]
    public async Task CreateCachedResponse_should_support_null_content()
    {
        // Arrange
        var middleware = new TestableOutputCacheMiddleware(
            _next, _loggerFactory.Object, _cache.Object, _cacheGenerator.Object);
        var message = new HttpResponseMessage(HttpStatusCode.NoContent);

        // Act
        var cached = await middleware.CreateCachedResponseAsync(new DownstreamResponse(message));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, cached.StatusCode);
        Assert.Equal(string.Empty, cached.Body);
        Assert.Contains(cached.ContentHeaders, h => h.Key == "Content-Length");
    }

    private void ThenTheMessageIs(string expected)
    {
        Assert.NotNull(_message);
        var msg = _message.Invoke();
        Assert.Equal(expected, msg);
    }

    private async Task WhenICallTheMiddlewareAsync()
    {
        _middleware = new OutputCacheMiddleware(_next, _loggerFactory.Object, _cache.Object, _cacheGenerator.Object);
        await _middleware.Invoke(_httpContext);
    }

    private void GivenThereIsACachedResponse(CachedResponse response)
    {
        _response = response;
        _cache
          .Setup(x => x.Get(It.IsAny<string>(), It.IsAny<string>()))
          .Returns(_response);
    }

    private void GivenResponseIsNotCached(HttpResponseMessage responseMessage)
    {
        _httpContext.Items.UpsertDownstreamResponse(new DownstreamResponse(responseMessage));
    }

    private void GivenTheDownstreamRouteIs(CacheOptions options = null)
    {
        var downRoute = new DownstreamRouteBuilder()
            .WithCacheOptions(options ?? new(100, "kanken", null, false))
            .WithUpstreamHttpMethod([ "Get" ])
            .Build();
        var route = new Route(downRoute)
        {
            UpstreamHttpMethod = [HttpMethod.Get],
        };
        _httpContext.Items.UpsertTemplatePlaceholderNameAndValues(route.TemplatePlaceholderNameAndValues);
        _httpContext.Items.UpsertDownstreamRoute(route.DownstreamRoute[0]);
    }

    private void ThenTheCacheGetIsCalledCorrectly()
    {
        _cache.Verify(
            x => x.Get(It.IsAny<string>(), It.IsAny<string>()),
            Times.Once);
    }

    private void ThenTheCacheAddIsCalled(Func<Times> howMany = null)
    {
        _cache.Verify(
            x => x.Add(It.IsAny<string>(), It.IsAny<CachedResponse>(), It.IsAny<string>(), It.IsAny<TimeSpan>()),
            howMany ?? Times.Once);
    }

    private sealed class NotCacheableOutputCacheMiddleware(
        RequestDelegate next,
        IOcelotLoggerFactory loggerFactory,
        IOcelotCache<CachedResponse> outputCache,
        ICacheKeyGenerator cacheGenerator)
        : OutputCacheMiddleware(next, loggerFactory, outputCache, cacheGenerator)
    {
        protected override bool IsStatusToBeCached(HttpContext context, out DownstreamResponse response)
        {
            response = context.Items.DownstreamResponse();
            return false;
        }
    }

    private sealed class TestableOutputCacheMiddleware(
        RequestDelegate next,
        IOcelotLoggerFactory loggerFactory,
        IOcelotCache<CachedResponse> outputCache,
        ICacheKeyGenerator cacheGenerator)
        : OutputCacheMiddleware(next, loggerFactory, outputCache, cacheGenerator)
    {
        public Task<CachedResponse> CreateCachedResponseAsync(DownstreamResponse response)
            => CreateCachedResponse(response);
    }
}
