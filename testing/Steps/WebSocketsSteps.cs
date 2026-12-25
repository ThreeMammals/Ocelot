using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ocelot.Middleware;
using Ocelot.WebSockets;
using Shouldly;
using System.Net;
using System.Net.WebSockets;
using System.Text;

namespace Ocelot.Testing.Steps;

public class WebSocketsSteps : AcceptanceSteps
{
    private const int MessageCount = 10;
    private static readonly TimeSpan ResponseTimeout = TimeSpan.FromSeconds(10);
    private readonly WebSocketsFactory _factory = new();
    private readonly List<string> _secondRecieved = new();
    protected readonly List<string> _firstRecieved = new();

    public virtual string Skipped_In_CI_CD => "Skipped in CI/CD! Running the test in a local development environment is sufficient to ensure the quality of the related WebSocket features.";
    public override void SkipWhen(Func<bool>? when = null, string? message = null)
        => base.SkipWhen(when ?? IsCiCd, message ?? Skipped_In_CI_CD);

    protected static void WithConsole(WebHostBuilderContext context, ILoggingBuilder logging) => logging
        .AddConfiguration(context.Configuration.GetSection("Logging"))
        .AddConsole();
    protected static void WithConfiguration(WebHostBuilderContext hosting, IConfigurationBuilder config) => config
        .SetBasePath(hosting.HostingEnvironment.ContentRootPath);
    protected static void WithoutServices(IServiceCollection services) { }

    protected Task GivenWebSocketServiceIsRunningOnAsync(string url, Action<KestrelServerOptions> options, Func<HttpContext, Func<Task>, Task> middleware) =>
        handler.GivenThereIsAServiceRunningOnAsync(url,
            WithConfiguration,
            WithConsole,
            WithoutServices,
            app => app.UseWebSockets().Use(middleware),
            web => web.UseUrls(url).ConfigureKestrel(options).UseKestrel() // UseKestrelHttpsConfiguration()
        );

    protected void ThenBothDownstreamServicesAreCalled()
    {
        _firstRecieved.Count.ShouldBe(MessageCount);
        _firstRecieved.ForEach(x => x.ShouldBe("test"));
        _secondRecieved.Count.ShouldBe(MessageCount);
        _secondRecieved.ForEach(x => x.ShouldBe("chocolate"));
    }

    protected Task GivenWebSocketsServiceIsRunningAsync(int port, string path, Func<WebSocket, CancellationToken, Task> webSocketHandler)
    {
        async Task TheMiddleware(HttpContext context, Func<Task> next)
        {
            if (context.Request.Path != path)
            {
                await next();
                return;
            }
            if (context.WebSockets.IsWebSocketRequest)
            {
                var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                await webSocketHandler(webSocket, context.RequestAborted);
            }
            else
            {
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            }
        }
        void NoOptions(KestrelServerOptions options) { }
        var url = DownstreamUrl(port);
        return GivenWebSocketServiceIsRunningOnAsync(url, NoOptions, TheMiddleware);
    }

    protected Task GivenWebSocketsHttp2ServiceIsRunningAsync(int port, Func<WebSocket, CancellationToken, Task> webSocketHandler)
    {
        async Task TheMiddleware(HttpContext context, Func<Task> next)
        {
            if (context.WebSockets.IsWebSocketRequest)
            {
                var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                await webSocketHandler(webSocket, context.RequestAborted);
            }
            else
            {
                await next();
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            }
        }
        void WithOptions(KestrelServerOptions options) => options.ListenAnyIP(port, WithHttp2);
        var url = DownstreamUrl(port, Uri.UriSchemeHttps);
        return GivenWebSocketServiceIsRunningOnAsync(url, WithOptions, TheMiddleware);
    }

    protected virtual async Task EchoAsync(WebSocket ws, CancellationToken token)
    {
        try
        {
            var buffer = new byte[1024 * 4];
            WebSocketReceiveResult result;
            while (true)
            {
                Array.Clear(buffer);
                result = await ws.ReceiveAsync(buffer, token);
                if (result.CloseStatus.HasValue)
                    break;
                var echo = new ArraySegment<byte>(buffer, 0, result.Count);
                await ws.SendAsync(echo, result.MessageType, result.EndOfMessage, token);
            }

            await ws.CloseAsync(result.CloseStatus.Value, result.CloseStatusDescription, token);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    protected virtual async Task MessageAsync(WebSocket webSocket, CancellationToken token)
    {
        try
        {
            var buffer = new byte[1024 * 4];
            var bytes = Encoding.UTF8.GetBytes("chocolate");
            var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
            while (!result.CloseStatus.HasValue)
            {
                await webSocket.SendAsync(new ArraySegment<byte>(bytes), result.MessageType, result.EndOfMessage, token);
                result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
            }
            await webSocket.CloseAsync(result.CloseStatus.Value, result.CloseStatusDescription, token);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    protected virtual async Task Sending(IClientWebSocket client, Task responsesReceived, CancellationToken token)
    {
        var line = "test";
        for (var i = 0; i < MessageCount; i++)
        {
            var bytes = Encoding.UTF8.GetBytes(line);
            await client.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, token);
            await Task.Delay(10, token);
        }
        await responsesReceived.WaitAsync(ResponseTimeout, token);
        await client.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, string.Empty, token);
    }
    protected virtual async Task Receiving(
        IClientWebSocket client,
        List<string> received,
        TaskCompletionSource responsesReceived,
        CancellationToken token)
    {
        var buffer = new byte[1024 * 4];
        while (true)
        {
            var result = await client.ReceiveAsync(new ArraySegment<byte>(buffer), token);
            if (result.MessageType == WebSocketMessageType.Text)
            {
                received.Add(Encoding.UTF8.GetString(buffer, 0, result.Count));
                if (received.Count == MessageCount)
                {
                    responsesReceived.TrySetResult();
                }
            }
            else if (result.MessageType == WebSocketMessageType.Close)
            {
                if (client.State != WebSocketState.Closed)
                {
                    // Last version, the client state is CloseReceived
                    // Valid states are: Open, CloseReceived, CloseSent
                    await client.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, token);
                }
                break;
            }
        }
    }

    protected virtual async Task StartClient(Uri url, CancellationToken token)
    {
        var client = _factory.CreateClient();
        await client.ConnectAsync(url, token);

        var responsesReceived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var receiving = Receiving(client, _firstRecieved, responsesReceived, token);
        var sending = Sending(client, responsesReceived.Task, token);
        await Task.WhenAll(sending, receiving);
    }

    protected async Task StartSecondClient(Uri url, CancellationToken token)
    {
        await Task.Delay(500, token);
        var client = _factory.CreateClient();
        await client.ConnectAsync(url, token);

        var responsesReceived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var receiving = Receiving(client, _secondRecieved, responsesReceived, token);
        var sending = Sending(client, responsesReceived.Task, token);
        await Task.WhenAll(sending, receiving);
    }

    protected Task WhenIStartTheClients(int port)
    {
        var url = new UriBuilder(Uri.UriSchemeWs, "localhost", port).Uri;
        var firstClient = StartClient(url, CancelMe);
        var secondClient = StartSecondClient(url, CancelMe);
        return Task.WhenAll(firstClient, secondClient);
    }

    protected Task StartOcelotWithWebSockets(int port, Action<IServiceCollection> configureServices)
        => StartOcelotWithWebSockets(port, Uri.UriSchemeHttp, configureServices);
    protected Task StartOcelotWithWebSockets(int port, string scheme, Action<IServiceCollection> configureServices)
    {
        var url = DownstreamUrl(port, scheme);
        void ConfigureWebHost(IWebHostBuilder b) => b
            .UseUrls(url)
            .ConfigureLogging(WithConsole);
        return GivenOcelotHostIsRunning(WithBasicConfiguration, configureServices ?? WithAddOcelot,
            WithWebSockets, null, ConfigureWebHost, null);
    }

    protected Task StartOcelotWithWebSockets(int port, Action<IServiceCollection> configureServices, OcelotPipelineConfiguration pipelineConfig)
    {
        var url = DownstreamUrl(port);
        void ConfigureWebHost(IWebHostBuilder b) => b
            .UseUrls(url)
            .ConfigureLogging(WithConsole);
        void WithWebSocketsAndConfig(IApplicationBuilder app)
            => app.UseOcelot(pipelineConfig).Wait(); // internally called UseWebSockets() since version 25.0
        return GivenOcelotHostIsRunning(WithBasicConfiguration, configureServices ?? WithAddOcelot,
            WithWebSocketsAndConfig, null, ConfigureWebHost, null);
    }

    protected static void WithWebSockets(IApplicationBuilder app)
        => app.UseOcelot().Wait(); // internally called UseWebSockets() since version 25.0
    protected static void WithHttp2(ListenOptions options)
    {
        options.Protocols = HttpProtocols.Http2;
        options.UseHttps("mycert2.pfx", "password");
    }
    protected Task StartHttp2OcelotWithWebSockets(int port)
    {
        void WithOptions(KestrelServerOptions o) => o.ListenAnyIP(port, WithHttp2);
        var url = DownstreamUrl(port, Uri.UriSchemeHttps);
        void ConfigureWebHost(IWebHostBuilder b) => b.UseUrls(url)
            .ConfigureLogging(WithConsole)
            .ConfigureKestrel(WithOptions).UseKestrel(); // UseKestrelHttpsConfiguration()
        return GivenOcelotHostIsRunning(WithBasicConfiguration, WithAddOcelot, WithWebSockets, null, ConfigureWebHost, null);
    }
}
