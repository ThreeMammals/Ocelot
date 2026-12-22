using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.MiddlewareAnalysis;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ocelot.Authorization;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Repository;
using Ocelot.DependencyInjection;
using Ocelot.Infrastructure;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Creators;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Multiplexer;
using Ocelot.QualityOfService;
using Ocelot.Requester;
using Ocelot.Responses;
using Ocelot.Security;
using Ocelot.ServiceDiscovery;
using Ocelot.ServiceDiscovery.Providers;
using Ocelot.UnitTests.Multiplexer;
using Ocelot.UnitTests.Requester;
using Ocelot.Values;
using System.Reflection;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace Ocelot.UnitTests.DependencyInjection;

public class OcelotBuilderTests : UnitTest
{
    private readonly IConfiguration _configRoot;
    private readonly IServiceCollection _services;
    private IServiceProvider _serviceProvider;
    private IOcelotBuilder _ocelotBuilder;

    public OcelotBuilderTests()
    {
        _configRoot = new ConfigurationRoot(new List<IConfigurationProvider>());
        _services = new ServiceCollection();
        _services.AddSingleton(GetHostingEnvironment());
        _services.AddSingleton(_configRoot);
    }

    private static IWebHostEnvironment GetHostingEnvironment()
    {
        var environment = new Mock<IWebHostEnvironment>();
        environment.Setup(e => e.ApplicationName)
            .Returns(typeof(OcelotBuilderTests).GetTypeInfo().Assembly.GetName().Name);
        return environment.Object;
    }

    [Fact]
    [Trait("Feat", "224")] // https://github.com/ThreeMammals/Ocelot/pull/224
    [Trait("Feat", "269")] // https://github.com/ThreeMammals/Ocelot/pull/269
    [Trait("Bug", "456")] // https://github.com/ThreeMammals/Ocelot/pull/456
    public void AddDelegatingHandler_Generic_NotGlobal()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddDelegatingHandler<FakeDelegatingHandler>();
        _ocelotBuilder.AddDelegatingHandler<FakeDelegatingHandlerTwo>();

        // Assert
        ThenTheProviderIsRegisteredAndReturnsSpecificHandlers<FakeDelegatingHandler, FakeDelegatingHandlerTwo>();
        ThenTheSpecificHandlersAreTransient();
    }

    [Fact]
    [Trait("Feat", "224")] // https://github.com/ThreeMammals/Ocelot/pull/224
    [Trait("Feat", "269")] // https://github.com/ThreeMammals/Ocelot/pull/269
    [Trait("Bug", "456")] // https://github.com/ThreeMammals/Ocelot/pull/456
    public void AddDelegatingHandler_Generic_Global()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddDelegatingHandler<FakeDelegatingHandler>(true);
        _ocelotBuilder.AddDelegatingHandler<FakeDelegatingHandlerTwo>(true);

        // Assert
        ThenTheProviderIsRegisteredAndReturnsHandlers<FakeDelegatingHandler, FakeDelegatingHandlerTwo>();
        ThenTheGlobalHandlersAreTransient();
    }

    [Fact]
    [Trait("Feat", "943")] // https://github.com/ThreeMammals/Ocelot/pull/943
    public void AddDelegatingHandler_Type_TypeCheck()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        var ex = Assert.Throws<ArgumentOutOfRangeException>(
            () => _ocelotBuilder.AddDelegatingHandler(typeof(OcelotBuilderTests))); // OcelotBuilderTests type is not DelegatingHandler one

        // Assert
        Assert.Equal("delegateType", ex.ParamName);
        Assert.Equal(nameof(OcelotBuilderTests), (string)ex.ActualValue);
        Assert.Equal($"It is not a delegating handler (Parameter 'delegateType'){Environment.NewLine}Actual value was OcelotBuilderTests.", ex.Message);
    }

    [Fact]
    [Trait("Feat", "943")] // https://github.com/ThreeMammals/Ocelot/pull/943
    public void AddDelegatingHandler_Type_Global()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddDelegatingHandler(typeof(FakeDelegatingHandler), true);
        _ocelotBuilder.AddDelegatingHandler(typeof(FakeDelegatingHandlerTwo), true);

        // Assert
        ThenTheProviderIsRegisteredAndReturnsHandlers<FakeDelegatingHandler, FakeDelegatingHandlerTwo>();
        ThenTheGlobalHandlersAreTransient();
    }

    [Fact]
    [Trait("Feat", "943")] // https://github.com/ThreeMammals/Ocelot/pull/943
    public void AddDelegatingHandler_Type_NotGlobal()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddDelegatingHandler(typeof(FakeDelegatingHandler));
        _ocelotBuilder.AddDelegatingHandler(typeof(FakeDelegatingHandlerTwo));

        // Assert
        ThenTheProviderIsRegisteredAndReturnsSpecificHandlers<FakeDelegatingHandler, FakeDelegatingHandlerTwo>();
        ThenTheSpecificHandlersAreTransient();
    }

    [Fact]
    public void Should_set_up_services()
    {
        // Arrange, Act, Assert
        _ocelotBuilder = _services.AddOcelot(_configRoot);
    }

    [Fact]
    public void Should_return_ocelot_builder()
    {
        // Arrange, Act
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Assert
        _ocelotBuilder.ShouldBeOfType<OcelotBuilder>();
    }

    [Fact]
    public void Should_use_logger_factory()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);
        _serviceProvider = _services.BuildServiceProvider(true);

        // Act
        var logger = _serviceProvider.GetService<IFileConfigurationSetter>();

        // Assert
        logger.ShouldNotBeNull();
    }

    [Fact]
    public void Should_set_up_without_passing_in_config()
    {
        // Arrange, Act, Assert
        _ocelotBuilder = _services.AddOcelot();
    }

    [Fact]
    [Trait("PR", "1198")]
    public void AddDynamicRouting_RegistersCustomImplementation()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddDynamicRouting<FakeDynamicRouting>();
        _serviceProvider = _services.BuildServiceProvider(true);

        // Assert
        Assert.IsType<FakeDynamicRouting>(_serviceProvider.GetRequiredService<IDynamicRouting>());
    }

    [Fact]
    public void AddOcelot_RegistersConfiguredDynamicRouter()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["GlobalConfiguration:DynamicRouting:Router"] = nameof(MultipleSegmentUrlPathDynamicRouter),
                ["GlobalConfiguration:DynamicRouting:UrlPath:Delimiter"] = ":",
                ["GlobalConfiguration:DynamicRouting:UrlPath:Segments"] = "2",
            })
            .Build();
        _services.AddSingleton<IConfiguration>(configuration);

        // Act
        _services.AddOcelot(configuration);
        _serviceProvider = _services.BuildServiceProvider(true);

        // Assert
        var router = Assert.IsType<MultipleSegmentUrlPathDynamicRouter>(
            _serviceProvider.GetRequiredService<IDynamicRouting>());
        Assert.IsAssignableFrom<IUrlPathDynamicRouting>(router);
        Assert.Equal("authorization/api", router.GetServiceName("/authorization/api/path").Name);
        var options = _serviceProvider.GetRequiredService<IOptions<FileGlobalConfiguration>>().Value;
        Assert.Equal(':', options.DynamicRouting.UrlPath.Delimiter);
        Assert.Equal(2, options.DynamicRouting.UrlPath.Segments);
    }

    [Fact]
    [Trait("PR", "1198")]
    public void AddDynamicRouting_RegistersConfiguredOptions()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(
            options => options.Delimiter = '#');
        _serviceProvider = _services.BuildServiceProvider(true);

        // Assert
        var router = _serviceProvider.GetRequiredService<IDynamicRouting>() as IUrlPathDynamicRouting;
        Assert.NotNull(router);
        var actual = router.GetServiceName("/authorization/api#details");
        Assert.Equal("authorization/api", actual.Name);
        Assert.Equal('#', _serviceProvider
            .GetRequiredService<IOptions<MultipleSegmentUrlPathDynamicRouterOptions>>()
            .Value.Delimiter);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AddDynamicRouting_ConfiguresHeaderManagement(bool isHeaderManagement)
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(isHeaderManagement);
        _serviceProvider = _services.BuildServiceProvider(true);

        // Assert
        Assert.IsType<MultipleSegmentUrlPathDynamicRouter>(_serviceProvider.GetRequiredService<IDynamicRouting>());
        Assert.Equal(isHeaderManagement, _serviceProvider.GetRequiredService<IOptions<MultipleSegmentUrlPathDynamicRouterOptions>>().Value.Headers);
    }

    [Fact]
    [Trait("PR", "1221")]
    public void AddSecurity_RegistersCustomImplementation()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        var actual = _ocelotBuilder.AddSecurity<FakeSecurityPolicy>();
        _serviceProvider = _services.BuildServiceProvider(true);

        // Assert
        Assert.Same(_ocelotBuilder, actual);
        Assert.IsType<FakeSecurityPolicy>(_serviceProvider.GetRequiredService<ISecurityPolicy>());
        Assert.Single(_serviceProvider.GetServices<ISecurityPolicy>());
    }

    [Fact]
    public void Should_add_singleton_defined_aggregators()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddSingletonDefinedAggregator<TestDefinedAggregator>();
        _ocelotBuilder.AddSingletonDefinedAggregator<TestDefinedAggregator>();

        // Assert
        ThenTheProviderIsRegisteredAndReturnsSpecificAggregators<TestDefinedAggregator, TestDefinedAggregator>();

        // Then The Aggregators Are Singleton<TestDefinedAggregator, TestDefinedAggregator>
        var aggregators = _serviceProvider.GetServices<IDefinedAggregator>().ToList();
        var first = aggregators[0];
        aggregators = _serviceProvider.GetServices<IDefinedAggregator>().ToList();
        var second = aggregators[0];
        first.ShouldBe(second);
    }

    private sealed class FakeSecurityPolicy : ISecurityPolicy
    {
        public Response Security(DownstreamRoute downstreamRoute, HttpContext context) => new OkResponse();
        public Task<Response> SecurityAsync(DownstreamRoute downstreamRoute, HttpContext context) => Task.FromResult<Response>(new OkResponse());
    }

    private sealed class FakeDynamicRouting : IDynamicRouting
    {
        public HttpRequest Request => null;
        public string GetDownstreamPath() => string.Empty;
        public ServiceInfo GetServiceName() => new(string.Empty);
        public ServiceInfo GetServiceName(string upstreamUrlPath) => new(string.Empty);
        public object SetServiceName(object state, ServiceInfo service) => state;
    }

    [Fact]
    public void Should_add_transient_defined_aggregators()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddTransientDefinedAggregator<TestDefinedAggregator>();
        _ocelotBuilder.AddTransientDefinedAggregator<TestDefinedAggregator>();

        // Assert
        ThenTheProviderIsRegisteredAndReturnsSpecificAggregators<TestDefinedAggregator, TestDefinedAggregator>();

        // Then The Aggregators Are Transient<TestDefinedAggregator, TestDefinedAggregator>
        var aggregators = _serviceProvider.GetServices<IDefinedAggregator>().ToList();
        var first = aggregators[0];
        aggregators = _serviceProvider.GetServices<IDefinedAggregator>().ToList();
        var second = aggregators[0];
        first.ShouldNotBe(second);
    }

    [Fact]
    public void Should_add_custom_load_balancer_creators_by_default_ctor()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddCustomLoadBalancer<FakeCustomLoadBalancer>();

        // Assert
        ThenTheProviderIsRegisteredAndReturnsBothBuiltInAndCustomLoadBalancerCreators();
    }

    [Fact]
    public void Should_add_custom_load_balancer_creators_by_factory_method()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddCustomLoadBalancer(() => new FakeCustomLoadBalancer());

        // Assert
        ThenTheProviderIsRegisteredAndReturnsBothBuiltInAndCustomLoadBalancerCreators();
    }

    [Fact]
    public void Should_add_custom_load_balancer_creators_by_di_factory_method()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddCustomLoadBalancer(provider => new FakeCustomLoadBalancer());

        // Assert
        ThenTheProviderIsRegisteredAndReturnsBothBuiltInAndCustomLoadBalancerCreators();
    }

    [Fact]
    public void Should_add_custom_load_balancer_creators_by_factory_method_with_arguments()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddCustomLoadBalancer((route, discoveryProvider) => new FakeCustomLoadBalancer());

        // Assert
        ThenTheProviderIsRegisteredAndReturnsBothBuiltInAndCustomLoadBalancerCreators();
    }

    [Fact]
    public void Should_replace_iplaceholder()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddConfigPlaceholders();

        // Assert
        _serviceProvider = _services.BuildServiceProvider(true);
        var placeholders = _serviceProvider.GetService<IPlaceholders>();
        placeholders.ShouldBeOfType<ConfigAwarePlaceholders>();
    }

    [Fact]
    public void Should_add_custom_load_balancer_creators()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        _ocelotBuilder.AddCustomLoadBalancer((provider, route, discoveryProvider) => new FakeCustomLoadBalancer());

        // Assert
        ThenTheProviderIsRegisteredAndReturnsBothBuiltInAndCustomLoadBalancerCreators();
    }

    [Fact]
    public void Should_use_default_mvc_builder()
    {
        // Arrange, Act
        _ocelotBuilder = _services.AddOcelot();

        // Assert
        CstorShouldUseDefaultBuilderToInitMvcCoreBuilder();
    }

    private void CstorShouldUseDefaultBuilderToInitMvcCoreBuilder()
    {
        _ocelotBuilder.ShouldNotBeNull();
        _ocelotBuilder.MvcCoreBuilder.ShouldNotBeNull();
        _serviceProvider = _services.BuildServiceProvider(true);
        using IServiceScope scope = _serviceProvider.CreateScope();

        // .AddMvcCore()
        _serviceProvider.GetServices<IConfigureOptions<MvcOptions>>()
            .FirstOrDefault(s => s.GetType().Name == "MvcCoreMvcOptionsSetup")
            .ShouldNotBeNull();

        // .AddLogging()
        _serviceProvider.GetService<ILoggerFactory>()
            .ShouldNotBeNull().ShouldBeOfType<LoggerFactory>();
        _serviceProvider.GetService<IConfigureOptions<LoggerFilterOptions>>()
            .ShouldNotBeNull();

        // .AddMiddlewareAnalysis()
        _serviceProvider.GetService<IStartupFilter>()
            .ShouldNotBeNull().ShouldBeOfType<AnalysisStartupFilter>();

        // .AddWebEncoders()
        _serviceProvider.GetService<HtmlEncoder>().ShouldNotBeNull();
        _serviceProvider.GetService<JavaScriptEncoder>().ShouldNotBeNull();
        _serviceProvider.GetService<UrlEncoder>().ShouldNotBeNull();

        // .AddApplicationPart(assembly)
        IList<ApplicationPart> list = _ocelotBuilder.MvcCoreBuilder.PartManager.ApplicationParts;
        list.ShouldNotBeNull().Count.ShouldBe(2);
        list.ShouldContain(part => part.Name == "Ocelot");
        list.ShouldContain(part => part.Name == "Ocelot.UnitTests");

        // .AddControllersAsServices()
        _serviceProvider.GetService<IControllerActivator>()
            .ShouldNotBeNull().ShouldBeOfType<ServiceBasedControllerActivator>();

        // .AddAuthorization() -> .AddAuthorizationCore()
        //_serviceProvider.GetService<Microsoft.AspNetCore.Authorization.AuthorizationMetrics>()
        //    .ShouldNotBeNull().ShouldBeOfType<AuthorizationMetrics>();
        _serviceProvider.GetService<IAuthorizationService>().ShouldNotBeNull()
#if NET10_0_OR_GREATER
            .GetType().Name.ShouldBe("DefaultAuthorizationServiceImpl");
#else
            .ShouldBeOfType<DefaultAuthorizationService>();
#endif
        _serviceProvider.GetService<IAuthorizationPolicyProvider>()
            .ShouldNotBeNull().ShouldBeOfType<DefaultAuthorizationPolicyProvider>();
        _serviceProvider.GetService<IAuthorizationHandlerProvider>()
            .ShouldNotBeNull().ShouldBeOfType<DefaultAuthorizationHandlerProvider>();
        _serviceProvider.GetService<IAuthorizationEvaluator>()
            .ShouldNotBeNull().ShouldBeOfType<DefaultAuthorizationEvaluator>();
        _serviceProvider.GetService<IAuthorizationHandlerContextFactory>()
            .ShouldNotBeNull().ShouldBeOfType<DefaultAuthorizationHandlerContextFactory>();
        _serviceProvider.GetService<IAuthorizationHandler>()
            .ShouldNotBeNull().ShouldBeOfType<PassThroughAuthorizationHandler>();

        scope.ServiceProvider.GetService<IAuthenticationService>().ShouldNotBeNull()
#if NET10_0_OR_GREATER
            .GetType().Name.ShouldBe("AuthenticationServiceImpl");
#else
            .ShouldBeOfType<AuthenticationService>();
#endif
        _serviceProvider.GetService<IApplicationModelProvider>()
            .ShouldNotBeNull()
            .GetType().Name.ShouldBe("AuthorizationApplicationModelProvider");

        // .AddNewtonsoftJson()
        _serviceProvider.GetServices<IConfigureOptions<MvcOptions>>()
            .FirstOrDefault(s => s.GetType().Name == "NewtonsoftJsonMvcOptionsSetup")
            .ShouldNotBeNull();
        _serviceProvider.GetService<IActionResultExecutor<JsonResult>>()
            .ShouldNotBeNull()
            .GetType().Name.ShouldBe("NewtonsoftJsonResultExecutor");
        _serviceProvider.GetService<IJsonHelper>()
            .ShouldNotBeNull()
            .GetType().Name.ShouldBe("NewtonsoftJsonHelper");
    }

    [Fact]
    public void Should_use_custom_mvc_builder_no_configuration()
    {
        // Arrange, Act
        WhenISetupOcelotServicesWithCustomMvcBuider();

        // Assert
        CstorShouldUseCustomBuilderToInitMvcCoreBuilder();
        ShouldFindConfiguration();
    }

    [Theory]
    [Trait("PR", "1986")]
    [Trait("Issue", "1518")]
    [InlineData(false)]
    [InlineData(true)]
    public void Should_use_custom_mvc_builder_with_configuration(bool hasConfig)
    {
        // Arrange, Act
        WhenISetupOcelotServicesWithCustomMvcBuider(
            hasConfig ? _configRoot : null,
            true);

        // Assert
        CstorShouldUseCustomBuilderToInitMvcCoreBuilder();
        ShouldFindConfiguration();
    }

    [Fact]
    public void CreateInstance_CreatedFromImplementationInstance()
    {
        // Arrange
        var method = typeof(OcelotBuilder).GetMethod("CreateInstance", BindingFlags.NonPublic | BindingFlags.Static);
        ServiceDescriptor descriptor = new(GetType(), this);

        // Act
        var result = method.Invoke(null, [null, descriptor]);

        // Assert
        Assert.NotNull(result);
        Assert.IsType<OcelotBuilderTests>(result);
        Assert.Equal(this, result);
    }

    [Fact]
    public void CreateInstance_CreatedByImplementationFactory()
    {
        // Arrange
        var method = typeof(OcelotBuilder).GetMethod("CreateInstance", BindingFlags.NonPublic | BindingFlags.Static);

        object factory(IServiceProvider p) => this;
        ServiceDescriptor descriptor = new(GetType(), factory, ServiceLifetime.Singleton);

        // Act
        var result = method.Invoke(null, [null, descriptor]);

        // Assert
        Assert.NotNull(result);
        Assert.IsType<OcelotBuilderTests>(result);
        Assert.Equal(this, result);
    }

    private bool _fakeCustomBuilderCalled;
    private IMvcCoreBuilder FakeCustomBuilder(IMvcCoreBuilder builder, Assembly assembly)
    {
        _fakeCustomBuilderCalled = true;
        return builder.AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.WriteIndented = true;
            });
    }

    private void WhenISetupOcelotServicesWithCustomMvcBuider(IConfiguration configuration = null, bool useConfigParam = false)
    {
        _fakeCustomBuilderCalled = false;
        _ocelotBuilder = !useConfigParam
            ? _services.AddOcelotUsingBuilder(FakeCustomBuilder)
            : _services.AddOcelotUsingBuilder(configuration, FakeCustomBuilder);
    }

    private void CstorShouldUseCustomBuilderToInitMvcCoreBuilder()
    {
        _fakeCustomBuilderCalled.ShouldBeTrue();

        _ocelotBuilder.ShouldNotBeNull();
        _ocelotBuilder.MvcCoreBuilder.ShouldNotBeNull();
        _serviceProvider = _services.BuildServiceProvider(true);

        // .AddMvcCore()
        _serviceProvider.GetServices<IConfigureOptions<MvcOptions>>()
            .FirstOrDefault(s => s.GetType().Name == "MvcCoreMvcOptionsSetup")
            .ShouldNotBeNull();

        // .AddJsonOptions(options => { })
        _serviceProvider.GetService<IOptionsMonitorCache<JsonOptions>>()
            .ShouldNotBeNull().ShouldBeOfType<OptionsCache<JsonOptions>>();
        _serviceProvider.GetService<IConfigureOptions<JsonOptions>>()
            .ShouldNotBeNull().ShouldBeOfType<ConfigureNamedOptions<JsonOptions>>();
    }

    private void ShouldFindConfiguration()
    {
        _ocelotBuilder.ShouldNotBeNull();
        var actual = _ocelotBuilder.Configuration.ShouldNotBeNull();
        actual.Equals(_configRoot).ShouldBeTrue(); // check references equality
        actual.ShouldBe(_configRoot);
    }

    private void ThenTheSpecificHandlersAreTransient()
    {
        var handlers = _serviceProvider.GetServices<DelegatingHandler>().ToList();
        var first = handlers[0];
        handlers = _serviceProvider.GetServices<DelegatingHandler>().ToList();
        var second = handlers[0];
        first.ShouldNotBe(second);
    }

    private void ThenTheGlobalHandlersAreTransient()
    {
        var handlers = _serviceProvider.GetServices<GlobalDelegatingHandler>().ToList();
        var first = handlers[0].DelegatingHandler;
        handlers = _serviceProvider.GetServices<GlobalDelegatingHandler>().ToList();
        var second = handlers[0].DelegatingHandler;
        first.ShouldNotBe(second);
    }

    private void ThenTheProviderIsRegisteredAndReturnsHandlers<TOne, TWo>()
    {
        _serviceProvider = _services.BuildServiceProvider(true);
        var handlers = _serviceProvider.GetServices<GlobalDelegatingHandler>().ToList();
        handlers[0].DelegatingHandler.ShouldBeOfType<TOne>();
        handlers[1].DelegatingHandler.ShouldBeOfType<TWo>();
    }

    private void ThenTheProviderIsRegisteredAndReturnsSpecificHandlers<TOne, TWo>()
    {
        _serviceProvider = _services.BuildServiceProvider(true);
        var handlers = _serviceProvider.GetServices<DelegatingHandler>().ToList();
        handlers[0].ShouldBeOfType<TOne>();
        handlers[1].ShouldBeOfType<TWo>();
    }

    private void ThenTheProviderIsRegisteredAndReturnsSpecificAggregators<TOne, TWo>()
    {
        _serviceProvider = _services.BuildServiceProvider(true);
        var handlers = _serviceProvider.GetServices<IDefinedAggregator>().ToList();
        handlers[0].ShouldBeOfType<TOne>();
        handlers[1].ShouldBeOfType<TWo>();
    }

    private void ThenTheProviderIsRegisteredAndReturnsBothBuiltInAndCustomLoadBalancerCreators()
    {
        _serviceProvider = _services.BuildServiceProvider(true);
        var creators = _serviceProvider.GetServices<ILoadBalancerCreator>().ToList();
        creators.Count(c => c.GetType() == typeof(NoLoadBalancerCreator)).ShouldBe(1);
        creators.Count(c => c.GetType() == typeof(RoundRobinCreator)).ShouldBe(1);
        creators.Count(c => c.GetType() == typeof(CookieStickySessionsCreator)).ShouldBe(1);
        creators.Count(c => c.GetType() == typeof(LeastConnectionCreator)).ShouldBe(1);
        creators.Count(c => c.GetType() == typeof(DelegateInvokingLoadBalancerCreator<FakeCustomLoadBalancer>)).ShouldBe(1);
        _serviceProvider.GetRequiredService<ILoadBalancerStickySessionStorage>().ShouldBeOfType<MemoryCacheStickySessionStorage>();

        // Call Create
        var creator = creators.Single(c => c.GetType() == typeof(DelegateInvokingLoadBalancerCreator<FakeCustomLoadBalancer>));
        Assert.NotNull(creator);
        var route = new DownstreamRouteBuilder().Build();
        var provider = _serviceProvider.GetService<IServiceDiscoveryProvider>();
        var response = creator.Create(route, provider);
        Assert.NotNull(response);
        Assert.False(response.IsError);
        Assert.NotNull(response.Data);
        Assert.IsType<FakeCustomLoadBalancer>(response.Data);
    }

    private class FakeCustomLoadBalancer : ILoadBalancer
    {
        public string Type => nameof(FakeCustomLoadBalancer);
        public Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext httpContext) => throw new NotImplementedException();
        public void Release(ServiceHostAndPort hostAndPort) => throw new NotImplementedException();
    }

    [Fact]
    [Trait("Feat", "2384")] // https://github.com/ThreeMammals/Ocelot/issues/2384
    [Trait("PR", "2385")] // https://github.com/ThreeMammals/Ocelot/pull/2385
    public void AddQualityOfService_RegistersQosDelegatingHandlerDelegate()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        var result = _ocelotBuilder.AddQualityOfService();

        // Assert
        Assert.Same(_ocelotBuilder, result);
        _serviceProvider = _services.BuildServiceProvider(true);
        var handler = _serviceProvider.GetService<QosDelegatingHandlerDelegate>();
        Assert.NotNull(handler);
        Assert.Equal(QosDelegatingHandler.Create, handler);
    }

    [Fact]
    [Trait("Feat", "2384")] // https://github.com/ThreeMammals/Ocelot/issues/2384
    [Trait("PR", "2385")] // https://github.com/ThreeMammals/Ocelot/pull/2385
    public void AddQualityOfService_Generic_RegistersCustomHandlerDelegate()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        var result = _ocelotBuilder.AddQualityOfService<FakeCircuitBreakerHandler>();

        // Assert — fluent API returns the same builder
        Assert.Same(_ocelotBuilder, result);
        _serviceProvider = _services.BuildServiceProvider(true);
        var @delegate = _serviceProvider.GetService<QosDelegatingHandlerDelegate>();
        Assert.NotNull(@delegate);
        Assert.NotEqual(QosDelegatingHandler.Create, @delegate);

        // Invoke the delegate so that lines 362-363 are executed
        var route = new DownstreamRouteBuilder().WithQosOptions(new QoSOptions(2, 1000)).Build();
        var loggerMock = new Mock<IOcelotLogger>();
        var loggerFactoryMock = new Mock<IOcelotLoggerFactory>();
        loggerFactoryMock.Setup(x => x.CreateLogger<CircuitBreakerDelegatingHandler>())
            .Returns(loggerMock.Object);
        var contextAccessor = _serviceProvider.GetService<IHttpContextAccessor>();
        var handler = @delegate(route, contextAccessor, loggerFactoryMock.Object);
        Assert.NotNull(handler);
        Assert.IsType<FakeCircuitBreakerHandler>(handler);
    }

    private sealed class FakeCircuitBreakerHandler : CircuitBreakerDelegatingHandler
    {
        public FakeCircuitBreakerHandler(DownstreamRoute route, IOcelotLoggerFactory loggerFactory)
            : base(route, loggerFactory) { }
    }

    [Fact]
    public void AddConfigurationDelegate_RegistersDelegateAsSingleton()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);
        OcelotMiddlewareConfigurationDelegate configDelegate = _ => Task.CompletedTask;

        // Act
        var result = _ocelotBuilder.AddConfigurationDelegate(configDelegate);

        // Assert
        Assert.Same(_ocelotBuilder, result);
        _serviceProvider = _services.BuildServiceProvider(true);
        var resolved = _serviceProvider.GetService<OcelotMiddlewareConfigurationDelegate>();
        Assert.NotNull(resolved);
        Assert.Same(configDelegate, resolved);
    }

    [Fact]
    public void AddConfigurationPoller_NoParams_RegistersDefaultServices()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        var result = _ocelotBuilder.AddConfigurationPoller();

        // Assert
        Assert.Same(_ocelotBuilder, result);
        _serviceProvider = _services.BuildServiceProvider(true);
        var options = _serviceProvider.GetService<IFileConfigurationPollerOptions>();
        Assert.NotNull(options);
        Assert.IsType<InMemoryFileConfigurationPollerOptions>(options);
        var repo = _serviceProvider.GetService<IFileConfigurationRepository>();
        Assert.NotNull(repo);
        Assert.IsType<DiskFileConfigurationRepository>(repo);
    }

    [Fact]
    public void AddConfigurationDiscoveryPoller_RegistersCustomDiscoveryServices()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        var result = _ocelotBuilder.AddConfigurationDiscoveryPoller<
            FileConfigurationPoller,
            FakeDiscoveryPollerOptions,
            FakeDiskFileConfigurationRepository>();

        // Assert
        Assert.Same(_ocelotBuilder, result);
        _serviceProvider = _services.BuildServiceProvider(true);
        var options = _serviceProvider.GetService<IFileConfigurationPollerOptions>();
        Assert.NotNull(options);
        Assert.IsType<FakeDiscoveryPollerOptions>(options);
        var repo = _serviceProvider.GetService<IFileConfigurationRepository>();
        Assert.NotNull(repo);
        Assert.IsType<FakeDiskFileConfigurationRepository>(repo);
    }

    [Fact]
    public void AddConfigurationPollerGeneric_RegistersCustomServices()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        var result = _ocelotBuilder.AddConfigurationPoller<
            FileConfigurationPoller,
            InMemoryFileConfigurationPollerOptions,
            FakeDiskFileConfigurationRepository>();

        // Assert
        Assert.Same(_ocelotBuilder, result);
        _serviceProvider = _services.BuildServiceProvider(true);
        var options = _serviceProvider.GetService<IFileConfigurationPollerOptions>();
        Assert.NotNull(options);
        Assert.IsType<InMemoryFileConfigurationPollerOptions>(options);
        var repo = _serviceProvider.GetService<IFileConfigurationRepository>();
        Assert.NotNull(repo);
        Assert.IsType<FakeDiskFileConfigurationRepository>(repo);
    }

    [Fact]
    [Trait("Bug", "679")] // https://github.com/ThreeMammals/Ocelot/issues/679
    [Trait("PR", "2414")] // https://github.com/ThreeMammals/Ocelot/pull/2414
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public void AddOcelot_RouteClaimsRequirementWithUrlShapedKey_IsPreservedThroughRealPipeline()
    {
        // Arrange
        var route = new FileRoute();
        route.RouteClaimsRequirement.Add(ClaimTypes.Role, "Admin"); // URL-shaped key
        var config = new FileConfiguration();
        config.Routes.Add(route);

        var configuration = new ConfigurationBuilder()
            .AddOcelot(config, null, MergeOcelotJson.ToMemory)
            .Build();

        // Act
        _ocelotBuilder = _services.AddOcelot(configuration);
        _serviceProvider = _services.BuildServiceProvider(true);

        // Assert
        var added = _serviceProvider.GetRequiredService<IPostConfigureOptions<FileConfiguration>>();
        Assert.NotNull(added);
        Assert.IsType<RouteClaimsRequirementPostConfigureOptions>(added);
        var actual = _serviceProvider.GetRequiredService<IOptions<FileConfiguration>>().Value;
        var requirement = actual.Routes[0].RouteClaimsRequirement;
        Assert.Contains(ClaimTypes.Role, requirement.Keys);
        Assert.Equal("Admin", requirement[ClaimTypes.Role]);
    }

    private sealed class FakeDiscoveryPollerOptions : ServiceDiscoveryFileConfigurationPollerOptions
    {
        public FakeDiscoveryPollerOptions(IInternalConfigurationRepository internalRepo, IFileConfigurationRepository fileRepo)
            : base(internalRepo, fileRepo) { }
    }

    private sealed class FakeDiskFileConfigurationRepository : IFileConfigurationRepository
    {
        public FileConfiguration Get() => new();
        public Task<FileConfiguration> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(new FileConfiguration());
        public void Set(FileConfiguration configuration) { }
        public Task SetAsync(FileConfiguration configuration, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    [Fact]
    [Trait("PR", "1405")] // https://github.com/ThreeMammals/Ocelot/pull/1405
    [Trait("Feat", "1408")] // https://github.com/ThreeMammals/Ocelot/issues/1408
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public void AddLoadBalancerStickySessionStorage_RegistersCustomImplementation()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        var actual = _ocelotBuilder.AddLoadBalancerStickySessionStorage<FakeStickySessionStorage>();
        _serviceProvider = _services.BuildServiceProvider(true);

        // Assert
        Assert.Same(_ocelotBuilder, actual);
        Assert.IsType<FakeStickySessionStorage>(
            _serviceProvider.GetRequiredService<ILoadBalancerStickySessionStorage>());
        Assert.Single(_serviceProvider.GetServices<ILoadBalancerStickySessionStorage>());
    }

    [Fact]
    [Trait("PR", "1405")] // https://github.com/ThreeMammals/Ocelot/pull/1405
    [Trait("Feat", "1408")] // https://github.com/ThreeMammals/Ocelot/issues/1408
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public void AddStickySessionStorage_RegistersCustomImplementation()
    {
        // Arrange
        _ocelotBuilder = _services.AddOcelot(_configRoot);

        // Act
        var actual = _ocelotBuilder.AddStickySessionStorage<FakeStickySessionStorage>();
        _serviceProvider = _services.BuildServiceProvider(true);

        // Assert
        Assert.Same(_ocelotBuilder, actual);
        Assert.IsType<FakeStickySessionStorage>(
            _serviceProvider.GetRequiredService<ILoadBalancerStickySessionStorage>());
        Assert.Single(_serviceProvider.GetServices<ILoadBalancerStickySessionStorage>());
    }

    private sealed class FakeStickySessionStorage : ILoadBalancerStickySessionStorage
    {
        public Task<StickySession> GetAsync(string key, CancellationToken cancellationToken = default)
            => Task.FromResult<StickySession>(null);

        public Task SetAsync(string key, StickySession session, TimeSpan expiration, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
