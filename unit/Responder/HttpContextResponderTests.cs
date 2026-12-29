using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using Ocelot.Headers;
using Ocelot.Middleware;
using Ocelot.Responder;

namespace Ocelot.UnitTests.Responder;

public class HttpContextResponderTests : UnitTest
{
    private readonly HttpContextResponder _responder;

    public HttpContextResponderTests()
    {
        var removeOutputHeaders = new RemoveOutputHeaders();
        _responder = new HttpContextResponder(removeOutputHeaders);
    }

    [Fact]
    public async Task Should_remove_transfer_encoding_header()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var response = new DownstreamResponse(new StringContent(string.Empty), HttpStatusCode.OK,
            new List<KeyValuePair<string, IEnumerable<string>>>
            {
                new(HeaderNames.TransferEncoding, ["woop"]),
            }, "some reason");

        // Act
        await _responder.SetResponseOnHttpContext(httpContext, response);

        // Assert
        var header = httpContext.Response.Headers.TransferEncoding;
        header.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_ignore_content_if_null()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var response = new DownstreamResponse(null, HttpStatusCode.OK,
            new List<KeyValuePair<string, IEnumerable<string>>>(), "some reason");

        // Assert
        await Should.NotThrowAsync(async () =>
        {
            // Act
            await _responder.SetResponseOnHttpContext(httpContext, response);
        });
    }

    [Fact]
    public async Task Should_have_content_length()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var response = new DownstreamResponse(new StringContent("test"), HttpStatusCode.OK,
            new List<KeyValuePair<string, IEnumerable<string>>>(), "some reason");

        // Act
        await _responder.SetResponseOnHttpContext(httpContext, response);

        // Assert
        var header = httpContext.Response.Headers.ContentLength;
        Assert.NotNull(header);
        Assert.True(header.HasValue);
        Assert.Equal(4, header.Value);
    }

    [Fact]
    public async Task Should_add_header()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var response = new DownstreamResponse(new StringContent(string.Empty), HttpStatusCode.OK,
            new List<KeyValuePair<string, IEnumerable<string>>>
            {
                new("test", new List<string> {"test"}),
            }, "some reason");

        // Act
        await _responder.SetResponseOnHttpContext(httpContext, response);

        // Assert
        var header = httpContext.Response.Headers["test"];
        header.First().ShouldBe("test");
    }

    [Fact]
    public async Task Should_add_reason_phrase()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var response = new DownstreamResponse(new StringContent(string.Empty), HttpStatusCode.OK,
            new List<KeyValuePair<string, IEnumerable<string>>>
            {
                new("test", new List<string> {"test"}),
            }, "some reason");

        // Act
        await _responder.SetResponseOnHttpContext(httpContext, response);

        // Assert
        httpContext.Response.HttpContext.Features.Get<IHttpResponseFeature>().ReasonPhrase.ShouldBe(response.ReasonPhrase);
    }

    [Fact]
    public void Should_call_without_exception()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();

        // Act, Assert
        _responder.SetErrorResponseOnContext(httpContext, 500);
    }

    [Fact]
    public async Task SetErrorResponseOnContext_HttpContext_DownstreamResponse()
    {
        // Arrange
        var context = new DefaultHttpContext();
        using var ms = new MemoryStream();
        context.Response.Body = ms; // replace Stream.Null !!!

        const string responseBody = "error payload";
        var downstream = new DownstreamResponse(
            new StringContent(responseBody),
            HttpStatusCode.BadRequest,
            new List<KeyValuePair<string, IEnumerable<string>>>(),
            "some reason");

        // Act
        await _responder.SetErrorResponseOnContext(context, downstream);

        // Assert
        Assert.NotNull(context.Response.Headers.ContentLength);
        Assert.Equal(downstream.Content.Headers.ContentLength, context.Response.Headers.ContentLength);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = context.Response.Body.AsString();
        Assert.Equal(responseBody, body);
    }

    #region PR 1387 -> https://github.com/ThreeMammals/Ocelot/pull/1387
    private const string Bearer = JwtBearerDefaults.AuthenticationScheme;

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_append_downstream_www_authenticate_headers()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Response.Headers.Append(HeaderNames.WWWAuthenticate, Bearer);
        var response = new DownstreamResponse(new StringContent(string.Empty), HttpStatusCode.Unauthorized,
            headers: new List<KeyValuePair<string, IEnumerable<string>>>
            {
                new(HeaderNames.WWWAuthenticate, ["Basic"]),
            },
            reasonPhrase: "unauthorized");

        // Act
        await _responder.SetResponseOnHttpContext(context, response);

        // Assert
        var values = context.Response.Headers.WWWAuthenticate;
        Assert.Contains(Bearer, values.ToArray());
        Assert.Contains("Basic", values.ToArray());
    }

    [Fact]
    [Trait("PR", "1387")]
    public void Should_replace_gateway_www_authenticate_challenge()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Response.Headers.Append(HeaderNames.WWWAuthenticate, Bearer);

        // Act
        _responder.SetAuthChallengeOnContext(context, new StringValues($"{Bearer} error=\"invalid_token\""));

        // Assert
        var values = context.Response.Headers.WWWAuthenticate;
        Assert.Equal([$"{Bearer} error=\"invalid_token\""], values.ToArray());
    }

    [Fact]
    [Trait("PR", "1387")]
    public void Should_not_set_empty_gateway_www_authenticate_challenge()
    {
        // Arrange
        var context = new DefaultHttpContext();

        // Act
        _responder.SetAuthChallengeOnContext(context, new StringValues());

        // Assert
        Assert.Equal(StringValues.Empty, context.Response.Headers.WWWAuthenticate);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_not_append_empty_downstream_www_authenticate_header()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var response = new DownstreamResponse(
            new StringContent(string.Empty), HttpStatusCode.Unauthorized,
            headers: new List<KeyValuePair<string, IEnumerable<string>>>
            {
                new(HeaderNames.WWWAuthenticate, []),
            },
            reasonPhrase: "unauthorized");

        // Act
        await _responder.SetResponseOnHttpContext(context, response);

        // Assert
        Assert.Equal(StringValues.Empty, context.Response.Headers.WWWAuthenticate);
    }

    [Fact]
    [Trait("PR", "1387")]
    public void Should_not_change_status_when_response_has_started()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var feature = new Mock<IHttpResponseFeature>();
        feature.SetupGet(x => x.HasStarted).Returns(true);
        feature.SetupGet(x => x.StatusCode).Returns(StatusCodes.Status200OK);
        context.Features.Set(feature.Object);
        context.Response.StatusCode = StatusCodes.Status200OK;

        // Act
        _responder.SetErrorResponseOnContext(context, StatusCodes.Status401Unauthorized);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_not_replace_existing_response_header()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Response.Headers.Append("test", "existing");
        var response = new DownstreamResponse(
            new StringContent(string.Empty), HttpStatusCode.OK,
            headers: new List<KeyValuePair<string, IEnumerable<string>>>
            {
                new("test", ["downstream"]),
            },
            reasonPhrase: "some reason");

        // Act
        await _responder.SetResponseOnHttpContext(context, response);

        // Assert
        var headerValues = context.Response.Headers["test"].ToArray();
        Assert.Equal(["existing"], headerValues);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_not_write_not_modified_response_content()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var response = new DownstreamResponse(
            new StringContent("ignored"), HttpStatusCode.NotModified,
            headers: new List<KeyValuePair<string, IEnumerable<string>>>(),
            reasonPhrase: "not modified");

        // Act
        await _responder.SetResponseOnHttpContext(context, response);

        // Assert
        Assert.Equal(StatusCodes.Status304NotModified, context.Response.StatusCode);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_not_write_zero_length_response_content()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var response = new DownstreamResponse(
            new StringContent(string.Empty), HttpStatusCode.OK,
            headers: new List<KeyValuePair<string, IEnumerable<string>>>(),
            reasonPhrase: "ok");

        // Act
        await _responder.SetResponseOnHttpContext(context, response);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }
    #endregion PR 1387
}
