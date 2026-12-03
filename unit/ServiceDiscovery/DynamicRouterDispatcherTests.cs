using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ocelot.Configuration.File;
using Ocelot.ServiceDiscovery;
using System.Reflection;

namespace Ocelot.UnitTests.ServiceDiscovery;

public class DynamicRouterDispatcherTests
{
    [Theory]
    [InlineData(false, null)]
    [InlineData(true, null)]
    [InlineData(true, "")]
    [InlineData(true, " ")]
    public void NoConfiguredRouter_UsesDefaultUrlPathRouting(bool isDynamicRouting, string routerName)
    {
        var contextAccessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        contextAccessor.HttpContext.Request.Path = "/service/path";
        var configuration = new FileGlobalConfiguration();
        if (isDynamicRouting)
            configuration.DynamicRouting = new() { Router = routerName };
        var router = CreateRouter(configuration, contextAccessor);

        Assert.Same(contextAccessor.HttpContext.Request, router.Request);
        Assert.Equal("service", router.GetServiceName().Name);
        Assert.Equal("/path", router.GetDownstreamPath());
        Assert.Equal("/one", router.GetDownstreamPath("/service/one"));
        Assert.Equal("other", router.GetServiceName("/other/two").Name);
        Assert.Equal("/service/", router.SetServiceName("/", new("service")));
    }

    [Fact]
    public void ConfiguredRouter_CanSwitchAndReuseInstances()
    {
        var contextAccessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        contextAccessor.HttpContext.Request.Path = "/request";
        var configuration = new FileGlobalConfiguration
        {
            DynamicRouting = new()
            {
                Router = typeof(DisposableUrlPathRouter).FullName,
            },
        };
        var tracker = new RouterTracker();
        var router = CreateRouter(configuration, contextAccessor, tracker);

        Assert.Equal("configured", router.GetServiceName("/configured").Name);
        Assert.Equal("configured", router.GetServiceName("/configured").Name);
        Assert.Equal("/downstream", router.GetDownstreamPath("/configured"));
        Assert.Equal("/url-path", router.SetServiceName("/", new("service")));
        tracker.Created.ShouldBe(1);

        configuration.DynamicRouting.Router = typeof(NonUrlPathRouter).FullName;
        Assert.Equal("direct", router.GetServiceName("/ignored").Name);
        Assert.Equal("/direct", router.GetDownstreamPath("/ignored"));

        configuration.DynamicRouting.Router = typeof(DisposableUrlPathRouter).FullName;
        Assert.Equal("configured", router.GetServiceName("/configured").Name);
        tracker.Created.ShouldBe(1);

        configuration.DynamicRouting.Router = null;
        Assert.Equal("request", router.GetServiceName("/request").Name);

        router.Dispose();
        tracker.Disposed.ShouldBe(1);
    }

    [Fact]
    public async Task ConfiguredRouter_CreatesSingleInstanceConcurrently()
    {
        var contextAccessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var configuration = new FileGlobalConfiguration
        {
            DynamicRouting = new()
            {
                Router = typeof(DisposableUrlPathRouter).FullName,
            },
        };
        var tracker = new RouterTracker();
        var router = CreateRouter(configuration, contextAccessor, tracker);

        await Task.WhenAll(Enumerable.Range(0, 32).Select(_ =>
            Task.Run(() => router.GetServiceName("/configured"))));

        tracker.Created.ShouldBe(1);
    }

    [Theory]
    [InlineData("MissingDynamicRouter")]
    [InlineData(nameof(DynamicRouterDispatcher))]
    public void InvalidConfiguredRouter_Throws(string routerName)
    {
        var configuration = new FileGlobalConfiguration
        {
            DynamicRouting = new() { Router = routerName },
        };
        var router = CreateRouter(configuration, new HttpContextAccessor());

        var exception = Assert.Throws<InvalidOperationException>(() => router.GetServiceName());

        Assert.Contains(routerName, exception.Message);
    }

    private MethodInfo IsResolved() => typeof(DynamicRouterDispatcher).GetMethod(nameof(IsResolved), BindingFlags.NonPublic | BindingFlags.Instance);

    [Fact]
    public void IsResolved_TryResolveDefaultRouter()
    {
        // Arrange
        var configuration = new FileGlobalConfiguration();
        var router = CreateRouter(configuration, new HttpContextAccessor());
        Type expected = typeof(NonUrlPathRouter);

        // Act
        object[] args = [expected.FullName, null];
        bool actual = (bool)IsResolved().Invoke(router, args);

        // Assert
        Assert.True(actual);
        Assert.Equal(expected, (Type)args[1]);
    }

    private static DynamicRouterDispatcher CreateRouter(
        FileGlobalConfiguration configuration, IHttpContextAccessor contextAccessor, RouterTracker tracker = null)
    {
        var monitor = new Mock<IOptionsMonitor<FileGlobalConfiguration>>();
        monitor.Setup(x => x.CurrentValue).Returns(() => configuration);
        var services = new ServiceCollection()
            .AddSingleton(contextAccessor)
            .AddSingleton(monitor.Object);
        if (tracker is not null)
        {
            services.AddSingleton(tracker);
        }

        var provider = services.BuildServiceProvider(true);
        return ActivatorUtilities.CreateInstance<DynamicRouterDispatcher>(provider);
    }

    private static DynamicRouterDispatcher CreateRouter(
        FileGlobalConfiguration configuration, IHttpContextAccessor contextAccessor)
        => CreateRouter(configuration, contextAccessor, null);

    public sealed class RouterTracker
    {
        public int Created { get; set; }
        public int Disposed { get; set; }
    }

    public sealed class DisposableUrlPathRouter : UrlPathDynamicRouter, IDisposable
    {
        private readonly RouterTracker _tracker;

        public DisposableUrlPathRouter(
            IHttpContextAccessor contextAccessor,
            RouterTracker tracker)
            : base(contextAccessor)
        {
            _tracker = tracker;
            tracker.Created++;
        }

        public override string GetDownstreamPath(string upstreamUrlPath) => "/downstream";
        public override ServiceInfo GetServiceName(string upstreamUrlPath) => new("configured");
        public override object SetServiceName(object state, ServiceInfo service) => "/url-path";
        public void Dispose() => _tracker.Disposed++;
    }

    public sealed class NonUrlPathRouter : IDynamicRouting
    {
        public HttpRequest Request => throw new NotSupportedException();
        public string GetDownstreamPath() => "/direct";
        public ServiceInfo GetServiceName() => new("direct");
        public object SetServiceName(object state, ServiceInfo service) => "/direct";
    }
}
