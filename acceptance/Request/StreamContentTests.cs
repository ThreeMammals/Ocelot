using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using System.Security.Cryptography;

namespace Ocelot.Acceptance.Request;

[Trait("TODO", "Update me!")]
public sealed class StreamContentTests : Steps
{
#if NET10_0_OR_GREATER
    // TODO Require fixing for net10.0 TFM or streaming feature review.
    [Fact(DisplayName = "TODO " + nameof(Should_stream_with_content_length))]
#else
    [Fact]
#endif
    [Trait("PR", "1972")] // https://github.com/ThreeMammals/Ocelot/pull/1972
    public async Task Should_stream_with_content_length()
    {
#if NET10_0_OR_GREATER
        Xunit.TestContext.Current.AddWarning(".NET 10 SDK can't handle 1GB — seems like a web server setting is limiting it.");
        var contentSize = 1024L * 1024L; // * 1024L; // 1GB
#else
        var contentSize = 1024L * 1024L * 1024L; // 1GB
#endif
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, HttpMethod.Post);
        var configuration = GivenConfiguration(route);
        using var content = new StreamTestContent(contentSize, false);
        GivenThereIsAServiceRunningOn(port, "/");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIPostUrlOnTheApiGateway("/", content);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync(contentSize + ";;" + contentSize);
    }


#if NET10_0_OR_GREATER
    // TODO Require fixing for net10.0 TFM or streaming feature review.
    [Fact(DisplayName = "TODO " + nameof(Should_stream_with_chunked_content))]
#else
    [Fact]
#endif
    [Trait("Feat", "928")] // https://github.com/ThreeMammals/Ocelot/issues/928
    [Trait("PR", "1972")] // https://github.com/ThreeMammals/Ocelot/pull/1972
    public async Task Should_stream_with_chunked_content()
    {
#if NET10_0_OR_GREATER
        Xunit.TestContext.Current.AddWarning(".NET 10 SDK can't handle 1GB — seems like a web server setting is limiting it.");
        var contentSize = 1024L * 1024L; // * 1024L; // 1GB
#else
        var contentSize = 1024L * 1024L * 1024L; // 1GB
#endif
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, HttpMethod.Post);
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/");
        GivenThereIsAConfiguration(configuration);
        await GivenOcelotIsRunningAsync();
        using var content = new StreamTestContent(contentSize, true);
        await WhenIPostUrlOnTheApiGateway("/", content);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync(";chunked;" + contentSize);
    }

    [Theory]
    [Trait("Bug", "2445")] // https://github.com/ThreeMammals/Ocelot/issues/2445
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Should_stream_http2_content_without_content_length(string method)
    {
        var contentSize = 1024L * 1024L; // 1MB
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, new HttpMethod(method));
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/");
        GivenThereIsAConfiguration(configuration);
        await GivenOcelotHostIsRunning(null, null, null, null, WithHttp2Endpoints, null);
        using var content = new StreamTestContent(contentSize, true);
        await WhenISendHttp2RequestToTheApiGateway(method, content);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync(";chunked;" + contentSize);
    }

    [Fact]
    [Trait("Bug", "2445")] // https://github.com/ThreeMammals/Ocelot/issues/2445
    public async Task Should_keep_content_headers_of_empty_http2_content()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, HttpMethod.Post);
        var configuration = GivenConfiguration(route);
        handler.GivenThereIsAServiceRunningOn(port, context
            => context.Response.WriteAsync(context.Request.ContentLength + ";" + context.Request.ContentType));
        GivenThereIsAConfiguration(configuration);
        await GivenOcelotHostIsRunning(null, null, null, null, WithHttp2Endpoints, null);
        using var content = new ByteArrayContent([]);
        content.Headers.ContentType = new("application/json");
        await WhenISendHttp2RequestToTheApiGateway(HttpMethods.Post, content);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("0;application/json");
    }

    private static void WithHttp2Endpoints(IWebHostBuilder builder)
        => builder.ConfigureKestrel(o => o.ConfigureEndpointDefaults(l => l.Protocols = HttpProtocols.Http2));

    private async Task WhenISendHttp2RequestToTheApiGateway(string method, HttpContent content)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), "/")
        {
            Content = content,
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
        };
        response = await ocelotClient.SendAsync(request, CancelMe);
    }

    public override void GivenThereIsAServiceRunningOn(int port, string basePath)
    {
        static void options(KestrelServerOptions o)
        {
            o.Limits.MaxRequestBodySize = long.MaxValue;
        }
        var baseUrl = DownstreamUrl(port);
        handler.GivenThereIsAServiceRunningOnWithKestrelOptions(baseUrl, basePath, options, async context =>
        {
            var request = context.Request;
            var response = context.Response;

            long streamLength = 0;
            int readBytes;
            var buffer = new byte[8192 - 1]; // Not aligned to sender

            do
            {
                readBytes = await request.Body.ReadAsync(buffer, 0, buffer.Length);
                streamLength += readBytes;
            } while (readBytes > 0);

            response.StatusCode = 200;
            await response.WriteAsync(request.ContentLength + ";" + request.Headers.TransferEncoding + ";" + streamLength);
        });
    }
}

internal class StreamTestContent : HttpContent
{
    private readonly long _size;
    private readonly bool _sendChunked;
    private readonly byte[] _dataBuffer;

    public StreamTestContent(long size, bool sendChunked)
    {
        _size = size;
        _sendChunked = sendChunked;
        _dataBuffer = RandomNumberGenerator.GetBytes(8192);
    }

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext context)
    {
        var remaining = _size;
        while (remaining > 0)
        {
            var count = (int)Math.Min(remaining, _dataBuffer.Length);
            await stream.WriteAsync(_dataBuffer, 0, count);
            remaining -= count;
        }
    }

    protected override bool TryComputeLength(out long length)
    {
        if (_sendChunked)
        {
            length = -1;
            return false;
        }
        else
        {
            length = _size;
            return true;
        }
    }
}
