using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.Logging;
using Ocelot.Testing.Steps;
using System.Collections;
using System.Diagnostics;
using System.Reflection;

namespace Ocelot.Acceptance.Core;

/// <summary>
/// TODO Move to separate Performance Testing (load testing) project.
/// </summary>
[Collection(nameof(SequentialTests))]
public sealed class LoadTests : ConcurrentSteps
{
    private string _downstreamPath;
    private string _downstreamQuery;

    /// <summary>
    /// This test should be moved to a separate project. It should be run during release only as an extra check for quality gates.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    [Fact]
    [Trait("PR", "1348")] // https://github.com/ThreeMammals/Ocelot/pull/1348
    [Trait("Bug", "2246")] // https://github.com/ThreeMammals/Ocelot/issues/2246
    public async Task ShouldLoadRegexCachingHeavily_NoMemoryLeaks()
    {
        SkipWhen();

        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/my-gateway/order/{orderNumber}", "/order/{orderNumber}");
        route.LoadBalancerOptions = new(nameof(NoLoadBalancer));

        var configuration = GivenConfiguration(route);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        GivenThereIsAServiceRunningOn(port, "/order/", "Hello from Donny");

        // Step 1: Measure memory consumption for constant upstream URL
        GC.Collect();
        var a = GC.GetGCMemoryInfo();
        var totalMemory = ToMegabytes(GC.GetTotalMemory(true));
        var currentProcess = Process.GetCurrentProcess();
        var memoryUsage = ToMegabytes(currentProcess.WorkingSet64);

        // Perform 50% of job for stable indicators
        await WhenIDoActionMultipleTimes(5_000, (i) => WhenIGetUrlOnTheApiGateway("/my-gateway/order/1")); // const url
        GC.Collect();
        var totalMemory0 = ToMegabytes(GC.GetTotalMemory(true));
        var process0 = Process.GetCurrentProcess();
        var memoryUsage0 = ToMegabytes(process0.WorkingSet64);

        await WhenIDoActionMultipleTimes(5_000, (i) => WhenIGetUrlOnTheApiGateway("/my-gateway/order/1")); // const url

        await WhenIGetUrlOnTheApiGateway("/my-gateway/order/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Donny");

        GC.Collect();
        var totalMemory1 = ToMegabytes(GC.GetTotalMemory(true));
        var process1 = Process.GetCurrentProcess();
        var memoryUsage1 = ToMegabytes(process1.WorkingSet64);

        // Step 2: Measure memory consumption for varying upstream URL
        // await WhenIDoActionForTime(TimeSpan.FromSeconds(30), (i) => WhenIGetUrlOnTheApiGatewayWithRequestId("/my-gateway/order/" + i)); // varying url
        await WhenIDoActionMultipleTimes(10_000, (i) => WhenIGetUrlOnTheApiGateway("/my-gateway/order/" + i)); // varying url

        GC.Collect();
        var totalMemory2 = ToMegabytes(GC.GetTotalMemory(true));
        var process2 = Process.GetCurrentProcess();
        var memoryUsage2 = ToMegabytes(process2.WorkingSet64);

        // Assert
        AssertDelta(totalMemory0, totalMemory1, totalMemory2);
        AssertDelta(memoryUsage0, memoryUsage1, memoryUsage2);
    }

    private static float ToMegabytes(long total) => (float)total / (1024 * 1024);

    private static void AssertDelta(float value0, float value1, float value2)
    {
        if (value1 <= value0)
            return;

        var delta = value1 - value0;
        if (value2 <= value1)
            return;

        var delta2 = value2 - value1;
        Assert.True(delta2 <= delta); // delta is not growing
    }

    private void GivenThereIsAServiceRunningOn(int port, string basePath, string responseBody)
    {
        handler.GivenThereIsAServiceRunningOn(port, basePath, MapGet);

        Task MapGet(HttpContext context)
        {
            _downstreamPath = !string.IsNullOrEmpty(context.Request.PathBase.Value)
                ? context.Request.PathBase.Value + context.Request.Path.Value
                : context.Request.Path.Value;
            _downstreamQuery = context.Request.QueryString.HasValue ? context.Request.QueryString.Value : string.Empty;
            var isOK = _downstreamPath.StartsWith(basePath);
            context.Response.StatusCode = isOK ? (int)HttpStatusCode.OK : (int)HttpStatusCode.NotFound;
            return context.Response.WriteAsync(isOK ? responseBody : nameof(HttpStatusCode.NotFound));
        }
    }

    public override void SkipWhen(Func<bool> when = null, string message = null)
        => Assert.SkipWhen(IsCiCd(),
            "Skipped in CI/CD! It should be moved to a separate project. It should be run during release only as an extra check for quality gates.");

    // Proposed during code review -> https://github.com/ThreeMammals/Ocelot/pull/2432#discussion_r4863161230
    [Fact]
    [Trait("Feat", "2431")] // https://github.com/ThreeMammals/Ocelot/issues/2431
    [Trait("PR", "2432")] // https://github.com/ThreeMammals/Ocelot/pull/2432
    public async Task ShouldLoadDiagnosticListenerObserverHeavily_NoMemoryLeaks()
    {
        SkipWhen();

        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/{everything}", "/{everything}");
        GivenThereIsAConfiguration(GivenConfiguration(route));
        handler.GivenThereIsAServiceRunningOn(port, context =>
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            return Task.CompletedTask;
        });
        GivenOcelotIsRunning(WithBasicConfiguration, WithAddOcelot, WithFailingMiddleware);

        // Every 10th request throws to raise the MiddlewareException event too
        await WhenIDoActionInParallel(100, 8, i => i % 10 == 0 ? "/fail/" + i : "/order/" + i);
        var cache = GetObserverPropertyGetters();
        cache.Count.ShouldBe(6); // 3 payload types of AnalysisMiddleware x the property names read by the observer

        await WhenIDoActionInParallel(20_000, 32, i => i % 10 == 0 ? "/fail/" + i : "/order/" + i + "?q=" + i);
        cache.Count.ShouldBe(6);

        // A payload with many properties adds only the names the observer reads: name and httpContext
        var payload = new {
            name = "big",
            httpContext = (HttpContext)new DefaultHttpContext(),
            a1 = 1, a2 = 2, a3 = 3, a4 = 4, a5 = 5, a6 = 6, a7 = 7, a8 = 8, a9 = 9, a10 = 10, a11 = 11, a12 = 12
        };
        var listener = OcelotServices.GetRequiredService<DiagnosticListener>();
        for (int i = 0; i < 1_000; i++)
        {
            listener.Write(OcelotDiagnosticListenerObserver.MiddlewareStarting, payload);
        }

        cache.Count.ShouldBe(8);

        // Other events are filtered out by the IsMiddlewareAnalysisEvent predicate
        listener.Write("Microsoft.AspNetCore.Hosting.BeginRequest", new { httpContext = 1, name = 2 });
        cache.Count.ShouldBe(8);
    }

    private static void WithFailingMiddleware(IApplicationBuilder app)
    {
        app.Use(async (context, next) =>
        {
            try
            {
                await next();
            }
            catch (InvalidOperationException)
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            }
        });
        app.Use((HttpContext context, RequestDelegate next) => context.Request.Path.StartsWithSegments("/fail")
            ? throw new InvalidOperationException("Diagnostics load test failure")
            : next(context));
        WithUseOcelot(app);
    }

    private Task WhenIDoActionInParallel(int times, int parallelism, Func<int, string> url)
        => Parallel.ForEachAsync(Enumerable.Range(0, times), new ParallelOptions { MaxDegreeOfParallelism = parallelism }, async (i, token) =>
        {
            using var response = await ocelotClient.GetAsync(url(i), token);
            ((int)response.StatusCode).ShouldBeOneOf([StatusCodes.Status200OK, StatusCodes.Status500InternalServerError]);
        });

    // The observer is internal, so its static cache is read via reflection
    private static ICollection GetObserverPropertyGetters() => (ICollection)typeof(OcelotDiagnosticListenerObserver)
        .GetField("PropertyGetters", BindingFlags.NonPublic | BindingFlags.Static)
        .GetValue(null);
}
