using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Ocelot.Acceptance.Administration;
using Ocelot.Acceptance.ServiceDiscovery.Custom;
using Ocelot.Configuration.ChangeTracking;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Repository;
using Ocelot.DependencyInjection;
using Ocelot.ServiceDiscovery;
using System.Net;
using System.Text;

namespace Ocelot.Acceptance.ServiceDiscovery;

[Trait("Feat", "1188")] // https://github.com/ThreeMammals/Ocelot/issues/1188
[Trait("PR", "1198")] // https://github.com/ThreeMammals/Ocelot/pull/1198
public sealed class MultipleSegmentUrlPathDynamicRoutingTests : DynamicSteps
{
    [Theory]
    [InlineData("/authorization$", "authorization", "/")]
    [InlineData("/authorization/api$", "authorization/api", "/")]
    [InlineData("/authorization/api/user$", "authorization/api/user", "/")]
    [InlineData("/authorization/jobs$", "authorization/jobs", "/")]
    [InlineData("/authorization/api/user$/path", "authorization/api/user", "/path")]
    [InlineData("/authorization/api/user$path", "authorization/api/user", "/path")]
    [InlineData("/authorization/api/user/$/path", "authorization/api/user", "/path")]
    [InlineData("/namespace.authorization/api$", "authorization/api", "/")]
    [InlineData("/namespace.authorization/api$/path", "authorization/api", "/path")]
    [InlineData("/namespace.authorization/api$/path?query", "authorization/api", "/path?query")]
    public async Task DelimiterMode_ShouldUseMultipleUpstreamPathSegmentsToFindService(
        string upstreamPath, string serviceName, string downstreamPath)
    {
        var port = PortFinder.GetRandomPort();
        var serviceUrls = new[] { DownstreamUrl(port) };
        var configuration = GivenDynamicRouting(new()
        {
            { serviceName, serviceUrls },
        });

        GivenMultipleServiceInstancesAreRunning(serviceUrls, serviceName);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithDynamicRouting);
        await WhenIGetUrlOnTheApiGateway(upstreamPath);

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, downstreamPath);
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Theory]
    [InlineData("/authorization/api%23", "authorization/api", "/")]
    [InlineData("/authorization/api%23path", "authorization/api", "/path")]
    public async Task DelimiterMode_ShouldUseOverriddenCustomDelimiterToFindService(
        string upstreamPath, string serviceName, string downstreamPath)
    {
        var port = PortFinder.GetRandomPort();
        var serviceUrls = new[] { DownstreamUrl(port) };
        var configuration = GivenDynamicRouting(new()
        {
            { serviceName, serviceUrls },
        });

        GivenMultipleServiceInstancesAreRunning(serviceUrls, serviceName);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(services => WithDynamicRouting<HashDelimiterRouting>(services));
        await WhenIGetUrlOnTheApiGateway(upstreamPath);

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, downstreamPath);
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Theory]
    [InlineData('#', "/authorization/api%23", "authorization/api", "/")]
    [InlineData(':', "/authorization/api%3Apath", "authorization/api", "/path")]
    [InlineData('@', "/authorization/api%40/path?query", "authorization/api", "/path?query")]
    public async Task DelimiterMode_ShouldUseEncodedConfiguredCustomDelimiterToFindService(
        char delimiter, string upstreamPath, string serviceName, string downstreamPath)
    {
        var port = PortFinder.GetRandomPort();
        var serviceUrls = new[] { DownstreamUrl(port) };
        var configuration = GivenDynamicRouting(new()
        {
            { serviceName, serviceUrls },
        });

        GivenMultipleServiceInstancesAreRunning(serviceUrls, serviceName);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(services => WithDelimiterOptions(services, delimiter));
        await WhenIGetUrlOnTheApiGateway(upstreamPath);

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, downstreamPath);
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Theory]
    [InlineData(':', "/authorization/api:", "authorization/api", "/")]
    [InlineData(':', "/authorization/api:path", "authorization/api", "/path")]
    [InlineData('@', "/authorization/api@/path?query", "authorization/api", "/path?query")]
    public async Task DelimiterMode_ShouldUseUnencodedConfiguredCustomDelimiterToFindService(
        char delimiter, string upstreamPath, string serviceName, string downstreamPath)
    {
        var port = PortFinder.GetRandomPort();
        var serviceUrls = new[] { DownstreamUrl(port) };
        var configuration = GivenDynamicRouting(new()
        {
            { serviceName, serviceUrls },
        });

        GivenMultipleServiceInstancesAreRunning(serviceUrls, serviceName);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(services => WithDelimiterOptions(services, delimiter));
        await WhenIGetUrlOnTheApiGateway(upstreamPath);

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, downstreamPath);
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Fact]
    public async Task JsonConfiguration_ShouldUseConfiguredDelimiter()
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var configuration = GivenDynamicRouting(new() { { "service/api", serviceUrls } });
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service/api");
        await GivenThereIsAJsonConfigurationAsync(configuration, new() { Delimiter = ':' });
        GivenOcelotIsRunning(services => WithDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(
            services, options => options.Delimiter = '@'));

        await WhenIGetUrlOnTheApiGateway("/service/api:path");

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Fact]
    public async Task JsonConfiguration_ShouldUseConfiguredSegmentCount()
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var configuration = GivenDynamicRouting(new() { { "service/api", serviceUrls } });
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service/api");
        await GivenThereIsAJsonConfigurationAsync(configuration, new() { Segments = 2 });
        GivenOcelotIsRunning(services => WithDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(
            services, options => options.Segments = 1));

        await WhenIGetUrlOnTheApiGateway("/service/api/path");

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Fact]
    public async Task DynamicRoutingConfiguration_ShouldRegisterRouterAndUseUrlPathOptions()
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var configuration = GivenDynamicRouting(new() { { "service/api", serviceUrls } });
        configuration.GlobalConfiguration.DynamicRouting = new()
        {
            Router = nameof(MultipleSegmentUrlPathDynamicRouter),
            UrlPath = new()
            {
                Segments = 2,
            },
        };
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service/api");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithDiscovery);

        await WhenIGetUrlOnTheApiGateway("/service/api/path");

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Fact]
    public async Task DynamicRoutingConfiguration_ShouldReloadUrlPathOptionsFromJsonProvider()
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var services = new Dictionary<string, IEnumerable<string>> { { "service/api", serviceUrls } };
        var initial = GivenDynamicRouting(services);
        initial.GlobalConfiguration.DynamicRouting = DynamicRoutingWithDelimiter(':');
        var updated = GivenDynamicRouting(services);
        updated.GlobalConfiguration.DynamicRouting = DynamicRoutingWithDelimiter('@');
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service/api");
        await GivenThereIsAJsonConfigurationAsync(initial, new() { Delimiter = ':' });
        GivenOcelotIsRunning(
            (context, configuration) => configuration
                .SetBasePath(context.HostingEnvironment.ContentRootPath)
                .AddOcelot(ocelotConfigFileName, false, true),
            WithDynamicRouterDispatcher);

        await WhenIGetUrlOnTheApiGateway("/service/api:path");
        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");

        await GivenThereIsAJsonConfigurationAsync(updated, new() { Delimiter = '@' });
        await ThenConfigurationOptionsShouldReload('@');
        await WhenIGetUrlOnTheApiGateway("/service/api@path");

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");
        ThenAllServicesShouldHaveBeenCalledTimes(2);
    }

    [Fact]
    public async Task DynamicRoutingConfiguration_ShouldReloadUrlPathOptionsFromAdministrationApi()
    {
        const string administrationPath = "/administration";
        var configFolder = Path.Combine(
            AppContext.BaseDirectory,
            Path.GetFileNameWithoutExtension(ocelotConfigFileName));
        Directory.CreateDirectory(configFolder);
        Folders.Add(configFolder);
        var configurationFile = Path.Combine(
            configFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var services = new Dictionary<string, IEnumerable<string>> { { "service/api", serviceUrls } };
        var initial = GivenDynamicRouting(services);
        initial.GlobalConfiguration.DynamicRouting = DynamicRoutingWithDelimiter(':');
        var updated = GivenDynamicRouting(services);
        updated.GlobalConfiguration.DynamicRouting = DynamicRoutingWithDelimiter('@');
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service/api");
        await GivenThereIsAJsonConfigurationAsync(
            initial, new() { Delimiter = ':' }, configurationFile);
        GivenOcelotIsRunning(
            (context, configuration) => configuration
                .SetBasePath(context.HostingEnvironment.ContentRootPath)
                .AddOcelot(configurationFile, false, true),
            servicesCollection =>
            {
                servicesCollection
                    .AddSingleton(DynamicRoutingDiscoveryFinder)
                    .AddOcelot()
                    .AddDynamicRouting<DynamicRouterDispatcher>()
                    .AddAdministration(administrationPath, "secret");
                servicesCollection.RemoveAll<IFileConfigurationRepository>();
                servicesCollection.AddSingleton<IFileConfigurationRepository>(provider =>
                    new DiskFileConfigurationRepository(
                        provider.GetRequiredService<IWebHostEnvironment>(),
                        provider.GetRequiredService<IOcelotConfigurationChangeTokenSource>(),
                        configFolder));
                servicesCollection.AddAuthorization(options =>
                    options.DefaultPolicy = new AuthorizationPolicyBuilder()
                        .RequireAssertion(_ => true)
                        .Build());
            });

        await GivenThereIsAJsonConfigurationAsync(
            initial, new() { Delimiter = ':' }, configurationFile);
        await ThenConfigurationOptionsShouldReload(':');
        await WhenIGetUrlOnTheApiGateway("/service/api:path");
        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");

        var json = System.Text.Json.JsonSerializer.Serialize(updated, JsonWebIndented);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        var administrationResponse = await ocelotClient.PostAsync(
            $"{administrationPath}/configuration", content, CancelMe);
        administrationResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        await ThenGlobalOptionsShouldReload('@');
        await ThenConfigurationOptionsShouldBeRemoved();
        await WhenIGetUrlOnTheApiGateway("/service/api@path");

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");
        ThenAllServicesShouldHaveBeenCalledTimes(2);
    }

    [Fact]
    public async Task DynamicRoutingConfiguration_ShouldSwitchRouterFromJsonProvider()
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var initial = GivenDynamicRouting(new() { { "service/api", serviceUrls } });
        initial.GlobalConfiguration.DynamicRouting = DynamicRoutingWithDelimiter(':');
        var updated = GivenDynamicRouting(new() { { "service/api", serviceUrls } });
        updated.GlobalConfiguration.DynamicRouting = new()
        {
            Router = typeof(FullyQualifiedDynamicRouter).FullName,
        };
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service/api");
        GivenThereIsAConfiguration(initial);
        GivenOcelotIsRunning(
            (context, configuration) => configuration
                .SetBasePath(context.HostingEnvironment.ContentRootPath)
                .AddOcelot(ocelotConfigFileName, false, true),
            WithDynamicRouterDispatcher);

        await WhenIGetUrlOnTheApiGateway("/service/api:path");
        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");

        GivenThereIsAConfiguration(updated);
        await ThenRouterShouldReload(typeof(FullyQualifiedDynamicRouter).FullName);
        await WhenIGetUrlOnTheApiGateway("/service/api%23path");

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");
        ThenAllServicesShouldHaveBeenCalledTimes(2);
    }

    [Fact]
    public async Task DynamicRoutingConfiguration_ShouldSwitchRouterFromAdministrationApi()
    {
        const string administrationPath = "/administration";
        var configFolder = Path.Combine(
            AppContext.BaseDirectory,
            Path.GetFileNameWithoutExtension(ocelotConfigFileName));
        Directory.CreateDirectory(configFolder);
        Folders.Add(configFolder);
        var configurationFile = Path.Combine(
            configFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var services = new Dictionary<string, IEnumerable<string>> { { "service/api", serviceUrls } };
        var initial = GivenDynamicRouting(services);
        initial.GlobalConfiguration.DynamicRouting = DynamicRoutingWithDelimiter(':');
        var updated = GivenDynamicRouting(services);
        updated.GlobalConfiguration.DynamicRouting = new()
        {
            Router = typeof(FullyQualifiedDynamicRouter).FullName,
        };
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service/api");
        GivenThereIsAConfiguration(initial, configurationFile);
        GivenOcelotIsRunning(
            (context, configuration) => configuration
                .SetBasePath(context.HostingEnvironment.ContentRootPath)
                .AddOcelot(configurationFile, false, false),
            servicesCollection =>
            {
                servicesCollection
                    .AddSingleton(DynamicRoutingDiscoveryFinder)
                    .AddOcelot()
                    .AddDynamicRouting<DynamicRouterDispatcher>()
                    .AddAdministration(administrationPath, "secret");
                servicesCollection.RemoveAll<IFileConfigurationRepository>();
                servicesCollection.AddSingleton<IFileConfigurationRepository>(provider =>
                    new DiskFileConfigurationRepository(
                        provider.GetRequiredService<IWebHostEnvironment>(),
                        provider.GetRequiredService<IOcelotConfigurationChangeTokenSource>(),
                        configFolder));
                servicesCollection.AddAuthorization(options =>
                    options.DefaultPolicy = new AuthorizationPolicyBuilder()
                        .RequireAssertion(_ => true)
                        .Build());
            });

        await WhenIGetUrlOnTheApiGateway("/service/api:path");
        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");

        var json = System.Text.Json.JsonSerializer.Serialize(updated, JsonWebIndented);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        var administrationResponse = await ocelotClient.PostAsync(
            $"{administrationPath}/configuration", content, CancelMe);
        administrationResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        await ThenRouterShouldReload(typeof(FullyQualifiedDynamicRouter).FullName);
        await WhenIGetUrlOnTheApiGateway("/service/api%23path");

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");
        ThenAllServicesShouldHaveBeenCalledTimes(2);
    }

    [Fact]
    public async Task DynamicRoutingConfiguration_ShouldRegisterFullyQualifiedCustomRouter()
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var configuration = GivenDynamicRouting(new() { { "service/api", serviceUrls } });
        configuration.GlobalConfiguration.DynamicRouting = new()
        {
            Router = typeof(FullyQualifiedDynamicRouter).FullName,
        };
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service/api");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithDiscovery);

        await WhenIGetUrlOnTheApiGateway("/service/api%23path");

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    private static FileDynamicRoutingOptions DynamicRoutingWithDelimiter(char delimiter) => new()
    {
        Router = nameof(MultipleSegmentUrlPathDynamicRouter),
        UrlPath = new()
        {
            Delimiter = delimiter,
        },
    };

    private async Task ThenGlobalOptionsShouldReload(char delimiter)
    {
        var options = OcelotServices.GetRequiredService<IOptionsMonitor<FileGlobalConfiguration>>();
        var reloaded = await Wait.For(10000).UntilAsync(
            _ => Task.FromResult(options.CurrentValue.DynamicRouting?.UrlPath?.Delimiter == delimiter),
            CancelMe);
        reloaded.ShouldBeTrue();
    }

    private async Task ThenRouterShouldReload(string router)
    {
        var options = OcelotServices.GetRequiredService<IOptionsMonitor<FileGlobalConfiguration>>();
        var reloaded = await Wait.For(10000).UntilAsync(
            _ => Task.FromResult(options.CurrentValue.DynamicRouting?.Router == router),
            CancelMe);
        reloaded.ShouldBeTrue();
    }

    private async Task ThenConfigurationOptionsShouldReload(char delimiter)
    {
        var configuration = OcelotServices.GetRequiredService<IConfiguration>();
        var path = $"GlobalConfiguration:{nameof(MultipleSegmentUrlPathDynamicRouter)}:"
            + nameof(MultipleSegmentUrlPathDynamicRouterOptions.Delimiter);
        var reloaded = await Wait.For(10000).UntilAsync(
            _ => Task.FromResult(configuration[path] == delimiter.ToString()),
            CancelMe);
        reloaded.ShouldBeTrue();
    }

    private async Task ThenConfigurationOptionsShouldBeRemoved()
    {
        var configuration = OcelotServices.GetRequiredService<IConfiguration>();
        var path = $"GlobalConfiguration:{nameof(MultipleSegmentUrlPathDynamicRouter)}:"
            + nameof(MultipleSegmentUrlPathDynamicRouterOptions.Delimiter);
        var removed = await Wait.For(10000).UntilAsync(
            _ => Task.FromResult(configuration[path] is null),
            CancelMe);
        removed.ShouldBeTrue();
    }

    [Fact]
    public async Task JsonConfiguration_ShouldEnableHeaderManagement()
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var configuration = GivenDynamicRouting(new() { { "service", serviceUrls } });
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service");
        await GivenThereIsAJsonConfigurationAsync(configuration, new(true) { Segments = 2 });
        GivenOcelotIsRunning(services => WithDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(
            services, options => options.IsHeaderManagement = false));
        GivenIAddAHeader(MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Segments, "1");

        await WhenIGetUrlOnTheApiGateway("/service/api/path");

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/api/path");
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Theory]
    [InlineData(true, "%23extra", null, "/service/api%23/path", "service/api", "/path")]
    [InlineData(true, "@extra", null, "/service/api@path", "service/api", "/path")]
    [InlineData(true, "@", "2", "/service/api/path", "service/api", "/path")]
    [InlineData(true, "@", "1", "/service/api:path", "service", "/api:path")]
    [InlineData(true, "@", "2", "/service/api/", "service/api", "/")]
    [InlineData(true, "@", "9", "/service/api/path", "service", "/api/path")]
    [InlineData(true, "@", "0", "/service/api@path", "service/api", "/path")]
    [InlineData(true, "@", "-1", "/service/api@path", "service/api", "/path")]
    [InlineData(true, "@", "invalid", "/service/api@path", "service/api", "/path")]
    [InlineData(true, "%2F", null, "/service/api:path", "service/api", "/path")]
    [InlineData(true, "%2F", null, "/service/api:path?query", "service/api", "/path?query")]
    [InlineData(false, "@", "1", "/service/api:path", "service/api", "/path")]
    public async Task SegmentsMode_ShouldApplyManagementHeadersAndFallbackToDelimiterMode(
        bool isHeaderManagement, string delimiter, string segments, string upstreamPath, string serviceName, string downstreamPath)
    {
        void WithOptions(MultipleSegmentUrlPathDynamicRouterOptions options)
        {
            options.Delimiter = ':';
            options.IsHeaderManagement = isHeaderManagement;
        }
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var configuration = GivenDynamicRouting(new() { { serviceName, serviceUrls } });
        GivenMultipleServiceInstancesAreRunning(serviceUrls, serviceName);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(services => WithDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(services, WithOptions));
        GivenIAddAHeader(MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Delimiter, delimiter);
        if (segments != null)
            GivenIAddAHeader(MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Segments, segments);

        await WhenIGetUrlOnTheApiGateway(upstreamPath);

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, downstreamPath);
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Fact]
    public async Task SegmentsMode_ShouldChangeSegmentCountPerRequest()
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var configuration = GivenDynamicRouting(new()
        {
            { "service", serviceUrls },
            { "service/api", serviceUrls },
        });
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(services => WithDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(
            services, options => options.IsHeaderManagement = true));

        const string header = MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Segments;
        GivenIAddAHeader(header, "2");
        await WhenIGetUrlOnTheApiGateway("/service/api/path?try=1");
        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path?try=1");

        ocelotClient.DefaultRequestHeaders.Remove(header);
        GivenIAddAHeader(header, "1");
        await WhenIGetUrlOnTheApiGateway("/service/api/path?try=2");
        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/api/path?try=2");
        ThenAllServicesShouldHaveBeenCalledTimes(2);
    }

    [Theory]
    [InlineData(1, "/service/api/path", "service", "/api/path")]
    [InlineData(2, "/service/api/path", "service/api", "/path")]
    [InlineData(3, "/service/api/path/downstream", "service/api/path", "/downstream")]
    public async Task SegmentsMode_ShouldUseConfiguredSegmentCount(
        int segments, string upstreamPath, string serviceName, string downstreamPath)
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var configuration = GivenDynamicRouting(new() { { serviceName, serviceUrls } });
        GivenMultipleServiceInstancesAreRunning(serviceUrls, serviceName);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(services => WithSegmentsOptions(services, segments));

        await WhenIGetUrlOnTheApiGateway(upstreamPath);

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, downstreamPath);
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Fact]
    public async Task SegmentsMode_ShouldUseOverriddenSegmentCount()
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var configuration = GivenDynamicRouting(new() { { "service/api", serviceUrls } });
        GivenMultipleServiceInstancesAreRunning(serviceUrls, "service/api");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(services => WithDynamicRouting<TwoSegmentsRouting>(
            services, options => options.Segments = 3));

        await WhenIGetUrlOnTheApiGateway("/service/api/path");

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, "/path");
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    [Theory]
    [InlineData("0", "@", "/service/api@downstream", "service/api", "/downstream")]
    [InlineData("2", "@", "/service/api/downstream", "service/api", "/downstream")]
    [InlineData("-1", "@", "/service/api/path/downstream", "service/api/path", "/downstream")]
    [InlineData("invalid", "@", "/service/api/path/downstream", "service/api/path", "/downstream")]
    public async Task SegmentsMode_ShouldApplyHeaderOverridesAndFallbacks(
        string segments, string delimiter, string upstreamPath, string serviceName, string downstreamPath)
    {
        var serviceUrls = new[] { DownstreamUrl(PortFinder.GetRandomPort()) };
        var configuration = GivenDynamicRouting(new() { { serviceName, serviceUrls } });
        GivenMultipleServiceInstancesAreRunning(serviceUrls, serviceName);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(services => WithDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(
            services, options =>
            {
                options.Delimiter = ':';
                options.IsHeaderManagement = true;
                options.Segments = 3;
            }));
        GivenIAddAHeader(MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Segments, segments);
        GivenIAddAHeader(MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Delimiter, delimiter);

        await WhenIGetUrlOnTheApiGateway(upstreamPath);

        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseHeaderIs(HeaderNames.Path, downstreamPath);
        ThenAllServicesShouldHaveBeenCalledTimes(1);
    }

    private void WithDynamicRouting(IServiceCollection services)
        => WithDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(services);

    private void WithDynamicRouterDispatcher(IServiceCollection services)
        => services
            .AddSingleton(DynamicRoutingDiscoveryFinder)
            .AddOcelot()
            .AddDynamicRouting<DynamicRouterDispatcher>();

    private void WithDelimiterOptions(IServiceCollection services, char delimiter)
        => _ = WithDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(services,
                options => options.Delimiter = delimiter);

    private void WithSegmentsOptions(IServiceCollection services, int segments)
        => _ = WithDynamicRouting<MultipleSegmentUrlPathDynamicRouter>(services,
                options => options.Segments = segments);

    private async Task GivenThereIsAJsonConfigurationAsync(
        FileConfiguration configuration,
        MultipleSegmentUrlPathDynamicRouterOptions options,
        string configurationFile = null)
    {
        configurationFile ??= ocelotConfigFileName;
        var json = await GivenThereIsAConfigurationAsync(configuration, configurationFile);
        var jobj = JObject.Parse(json) as JToken;
        var global = jobj.OcelotJSection(nameof(FileConfiguration.GlobalConfiguration));
        var router = new JObject
        {
            [nameof(options.Delimiter)] = options.Delimiter.ToString(),
            [nameof(options.IsHeaderManagement)] = options.IsHeaderManagement,
        };
        if (options.Segments.HasValue)
            router[nameof(options.Segments)] = options.Segments;
        global[nameof(MultipleSegmentUrlPathDynamicRouter)] = router;
        await File.WriteAllTextAsync(configurationFile, jobj.ToString(), CancelMe);
    }

    private sealed class HashDelimiterRouting(IHttpContextAccessor contextAccessor, IConfiguration configuration)
        : MultipleSegmentUrlPathDynamicRouter(contextAccessor, configuration)
    {
        protected override char Delimiter => '#';
    }

    private sealed class TwoSegmentsRouting(
        IHttpContextAccessor contextAccessor, IConfiguration configuration, IOptions<MultipleSegmentUrlPathDynamicRouterOptions> options)
        : MultipleSegmentUrlPathDynamicRouter(contextAccessor, configuration, options)
    {
        protected override int Segments => 2;
    }

}
