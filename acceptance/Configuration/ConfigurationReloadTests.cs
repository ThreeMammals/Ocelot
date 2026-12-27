using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.Configuration.ChangeTracking;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Repository;
using Ocelot.DependencyInjection;

namespace Ocelot.Acceptance.Configuration;

public sealed class ConfigurationReloadTests : Steps
{
    private readonly FileConfiguration _initialConfig;
    private readonly FileConfiguration _anotherConfig;
    private IOcelotConfigurationChangeTokenSource _changeToken;

    public ConfigurationReloadTests()
    {
        _initialConfig = GivenConfiguration();
        _initialConfig.GlobalConfiguration.RequestIdKey = "initialKey";
        _anotherConfig = GivenConfiguration();
        _anotherConfig.GlobalConfiguration.RequestIdKey = "someOtherKey";
    }

    [Fact]
    public async Task Should_reload_config_on_change()
    {
        GivenThereIsAConfiguration(_initialConfig);
        GivenOcelotIsRunningReloadingConfig(true);
        GivenThereIsAConfiguration(_anotherConfig);
        await ThenConfigShouldBeWithTimeout(_anotherConfig, 10000);
    }

    private async Task ThenConfigShouldBeWithTimeout(FileConfiguration fileConfig, int timeoutMs)
    {
        var result = await Wait.For(timeoutMs).UntilAsync(async (ct) =>
        {
            var internalConfigCreator = OcelotServices.GetService<IInternalConfigurationCreator>();
            var internalConfigRepo = OcelotServices.GetService<IInternalConfigurationRepository>();
            var internalConfig = internalConfigRepo.Get();
            var config = await internalConfigCreator.Create(fileConfig);
            return internalConfig.RequestId == config.Data.RequestId;
        }, CancelMe);
        result.ShouldBe(true);
    }

    [Fact]
    public async Task Should_not_reload_config_on_change()
    {
        GivenThereIsAConfiguration(_initialConfig);
        GivenOcelotIsRunningReloadingConfig(false);
        GivenThereIsAConfiguration(_anotherConfig);
        GivenIWait(MillisecondsToWaitForChangeToken);
        await ThenConfigShouldBe(_initialConfig);
    }

    private async Task ThenConfigShouldBe(FileConfiguration fileConfig)
    {
        var internalConfigCreator = OcelotServices.GetService<IInternalConfigurationCreator>();
        var internalConfigRepo = OcelotServices.GetService<IInternalConfigurationRepository>();
        var internalConfig = internalConfigRepo.Get();
        var config = await internalConfigCreator.Create(fileConfig);
        internalConfig.RequestId.ShouldBe(config.Data.RequestId);
    }

    [Fact]
    public void Should_trigger_change_token_on_change()
    {
        GivenThereIsAConfiguration(_initialConfig);
        GivenOcelotIsRunningReloadingConfig(true);
        GivenIHaveAChangeToken();
        GivenThereIsAConfiguration(_anotherConfig);
        GivenIWait(MillisecondsToWaitForChangeToken);
        TheChangeTokenShouldBeActive(true);
    }

    [Fact]
    public void Should_not_trigger_change_token_with_no_change()
    {
        GivenThereIsAConfiguration(_initialConfig);
        GivenOcelotIsRunningReloadingConfig(false);
        GivenIHaveAChangeToken();
        GivenIWait(MillisecondsToWaitForChangeToken); // Wait for prior activation to expire.
        GivenThereIsAConfiguration(_anotherConfig);
        GivenIWait(MillisecondsToWaitForChangeToken);
        TheChangeTokenShouldBeActive(false);
    }

    [Fact]
    [Trait("Feat", "692")] // https://github.com/ThreeMammals/Ocelot/issues/692
    public async Task Should_route_to_new_host_of_downstream_host_alias_after_config_reload()
    {
        var oldPort = PortFinder.GetRandomPort();
        var newPort = PortFinder.GetRandomPort();
        var route = GivenRoute(oldPort);
        route.DownstreamHostAndPorts = [new("{ServiceA}", 0)];
        var configuration = GivenConfiguration(route);
        configuration.GlobalConfiguration.DownstreamHosts.Add("ServiceA", Localhost(oldPort));
        GivenThereIsAServiceRunningOn(oldPort, "Hello from old ServiceA");
        GivenThereIsAServiceRunningOn(newPort, "Hello from new ServiceA");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunningReloadingConfig(true);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from old ServiceA");

        // The alias gets another host, the route is not changed
        configuration.GlobalConfiguration.DownstreamHosts["ServiceA"] = Localhost(newPort);
        GivenThereIsAConfiguration(configuration);
        await Wait.For(10_000).UntilAsync(async ct =>
        {
            await WhenIGetUrlOnTheApiGateway("/");
            return await response.Content.ReadAsStringAsync(ct) == "Hello from new ServiceA";
        }, CancelMe);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from new ServiceA");
    }

    private const int MillisecondsToWaitForChangeToken = (int)(OcelotConfigurationChangeToken.PollingIntervalSeconds * 1000) - 100;

    private void GivenOcelotIsRunningReloadingConfig(bool shouldReload)
    {
        GivenOcelotIsRunning((context, config) => config
            .SetBasePath(context.HostingEnvironment.ContentRootPath)
            .AddOcelot(ocelotConfigFileName, false, shouldReload));
    }

    private void GivenIHaveAChangeToken()
    {
        _changeToken = OcelotServices.GetRequiredService<IOcelotConfigurationChangeTokenSource>();
    }

    private void TheChangeTokenShouldBeActive(bool itShouldBeActive)
    {
        _changeToken.ChangeToken.HasChanged.ShouldBe(itShouldBeActive);
    }
}
