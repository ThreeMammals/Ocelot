namespace Ocelot.Acceptance.Configuration;

public class CannotStartOcelotTests : Steps
{
    private Exception _ex;

    [Fact]
    public async Task Should_throw_exception_if_dynamic_routing_type_is_not_found()
    {
        var invalidConfig = GivenConfiguration();
        invalidConfig.GlobalConfiguration.DynamicRouting = new("MissingDynamicRouter");
        GivenThereIsAConfiguration(invalidConfig);

        await WhenIAmTryingToStartOcelot();

        ThenExceptionMessageShouldBe($"Unable to start Ocelot, errors are:{NL}FileValidationFailedError: DynamicRouting.Router 'MissingDynamicRouter' must be a concrete IDynamicRouting type name in Ocelot.ServiceDiscovery or a fully qualified type name.{NL}");
    }

    [Fact]
    [Trait("Bug", "580")] // https://github.com/ThreeMammals/Ocelot/issues/580
    [Trait("Feat", "584")] // https://github.com/ThreeMammals/Ocelot/pull/584
    public async Task Should_throw_exception_if_cannot_start_because_service_discovery_provider_specified_in_config_but_no_service_discovery_provider_registered_with_dynamic_re_routes()
    {
        var invalidConfig = GivenConfiguration();
        invalidConfig.GlobalConfiguration.ServiceDiscoveryProvider = new()
        {
            Scheme = "https",
            Host = "localhost",
            Type = "Consul",
            Port = 8500,
        };
        GivenThereIsAConfiguration(invalidConfig);
        await WhenIAmTryingToStartOcelot();
        ThenExceptionMessageShouldBe($"Unable to start Ocelot, errors are:{NL}FileValidationFailedError: Unable to start Ocelot, errors are: Unable to start Ocelot because either a Route or GlobalConfiguration are using ServiceDiscoveryOptions but no matching ServiceDiscoveryFinderDelegate has been registered in dependency injection container. Are you missing a package like Ocelot.Discovery.Consul and services.AddConsul(), or the package and registration for your configured service discovery provider?{NL}");
    }

    [Fact]
    [Trait("Bug", "580")] // https://github.com/ThreeMammals/Ocelot/issues/580
    [Trait("Feat", "584")] // https://github.com/ThreeMammals/Ocelot/pull/584
    public async Task Should_throw_exception_if_cannot_start_because_service_discovery_provider_specified_in_config_but_no_service_discovery_provider_registered()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/laura", "/");
        var invalidConfig = GivenConfiguration(route);
        invalidConfig.GlobalConfiguration.ServiceDiscoveryProvider = new()
        {
            Scheme = "https",
            Host = "localhost",
            Type = "Consul",
            Port = 8500,
        };
        GivenThereIsAConfiguration(invalidConfig);
        await WhenIAmTryingToStartOcelot();
        ThenExceptionMessageShouldBe($"Unable to start Ocelot, errors are:{NL}FileValidationFailedError: Unable to start Ocelot, errors are: Unable to start Ocelot because either a Route or GlobalConfiguration are using ServiceDiscoveryOptions but no matching ServiceDiscoveryFinderDelegate has been registered in dependency injection container. Are you missing a package like Ocelot.Discovery.Consul and services.AddConsul(), or the package and registration for your configured service discovery provider?{NL}");
    }

    [Fact]
    [Trait("Bug", "568")] // https://github.com/ThreeMammals/Ocelot/issues/568
    [Trait("Feat", "578")] // https://github.com/ThreeMammals/Ocelot/pull/578
    public async Task Should_throw_exception_if_cannot_start_because_no_qos_delegate_registered_globally()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/laura", "/");
        var invalidConfig = GivenConfiguration(route);
        invalidConfig.GlobalConfiguration.QoSOptions = new()
        {
            TimeoutValue = 1,
            ExceptionsAllowedBeforeBreaking = 1,
        };
        GivenThereIsAConfiguration(invalidConfig);
        await WhenIAmTryingToStartOcelot();
        ThenExceptionMessageShouldBe($"Unable to start Ocelot, errors are:{NL}FileValidationFailedError: Unable to start Ocelot because either a Route or GlobalConfiguration is using QoSOptions, but no QosDelegatingHandlerDelegate has been registered in the dependency injection container. Are you missing an external package like Ocelot.QualityOfService.Polly (and calling AddPolly()), or the built-in QoS support (via AddQualityOfService())?{NL}");
    }

    [Fact]
    [Trait("Bug", "568")] // https://github.com/ThreeMammals/Ocelot/issues/568
    [Trait("Feat", "578")] // https://github.com/ThreeMammals/Ocelot/pull/578
    public async Task Should_throw_exception_if_cannot_start_because_no_qos_delegate_registered_for_re_route()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/laura", "/");
        route.QoSOptions = new()
        {
            TimeoutValue = 1,
            ExceptionsAllowedBeforeBreaking = 1,
        };
        var invalidConfig = GivenConfiguration(route);
        GivenThereIsAConfiguration(invalidConfig);
        await WhenIAmTryingToStartOcelot();
        ThenExceptionMessageShouldBe($"Unable to start Ocelot, errors are:{NL}FileValidationFailedError: Unable to start Ocelot because either a Route or GlobalConfiguration is using QoSOptions, but no QosDelegatingHandlerDelegate has been registered in the dependency injection container. Are you missing an external package like Ocelot.QualityOfService.Polly (and calling AddPolly()), or the built-in QoS support (via AddQualityOfService())?{NL}");
    }

    [Fact]
    [Trait("Bug", "156")] // https://github.com/ThreeMammals/Ocelot/issues/156
    [Trait("Feat", "160")] // https://github.com/ThreeMammals/Ocelot/pull/160
    public async Task Should_throw_exception_if_cannot_start()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "api", "test");
        var invalidConfig = GivenConfiguration(route);
        GivenThereIsAConfiguration(invalidConfig);
        await WhenIAmTryingToStartOcelot();
        ThenExceptionMessageShouldBe($"Unable to start Ocelot, errors are:{NL}FileValidationFailedError: Downstream Path Template test doesnt start with forward slash{NL}FileValidationFailedError: Upstream Path Template api doesnt start with forward slash{NL}");
    }

    [Fact]
    [Trait("Feat", "2436")] // https://github.com/ThreeMammals/Ocelot/issues/2436
    [Trait("PR", "2435")] // https://github.com/ThreeMammals/Ocelot/pull/2435
    public async Task Should_reject_service_fabric_when_feature_is_not_registered()
    {
        var invalidConfig = GivenConfiguration();
        invalidConfig.GlobalConfiguration.ServiceDiscoveryProvider = new()
        {
            Host = "localhost",
            Port = 19081,
            Type = "ServiceFabric",
        };
        GivenThereIsAConfiguration(invalidConfig);
        await WhenIAmTryingToStartOcelot();
        ThenExceptionMessageShouldBe($"Unable to start Ocelot, errors are:{NL}FileValidationFailedError: Unable to start Ocelot, errors are: Unable to start Ocelot because either a Route or GlobalConfiguration are using ServiceDiscoveryOptions but no matching ServiceDiscoveryFinderDelegate has been registered in dependency injection container. Are you missing a package like Ocelot.Discovery.Consul and services.AddConsul(), or the package and registration for your configured service discovery provider?{NL}");
    }

    [Fact]
    [Trait("Feat", "692")] // https://github.com/ThreeMammals/Ocelot/issues/692
    public async Task Should_throw_exception_if_cannot_start_because_downstream_host_alias_is_not_defined()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/laura", "/");
        route.DownstreamHostAndPorts = [new("{ServcieA}", 0)]; // a typo in the name of the alias
        var invalidConfig = GivenConfiguration(route);
        invalidConfig.GlobalConfiguration.DownstreamHosts.Add("ServiceA", Localhost(port));
        GivenThereIsAConfiguration(invalidConfig);
        await WhenIAmTryingToStartOcelot();
        ThenExceptionMessageShouldBe($"Unable to start Ocelot, errors are:{NL}FileValidationFailedError: Route '/laura' has undefined downstream host aliases: {{ServcieA}}! Aliases defined in GlobalConfiguration.DownstreamHosts: ServiceA.{NL}");
    }

    [Fact]
    [Trait("Feat", "692")] // https://github.com/ThreeMammals/Ocelot/issues/692
    public async Task Should_throw_exception_if_cannot_start_because_downstream_host_has_braces_but_is_not_alias_reference()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/laura", "/");
        route.DownstreamHostAndPorts = [new("{ServiceA}.internal", 0)]; // an alias must be the whole host
        var invalidConfig = GivenConfiguration(route);
        invalidConfig.GlobalConfiguration.DownstreamHosts.Add("ServiceA", Localhost(port));
        GivenThereIsAConfiguration(invalidConfig);
        await WhenIAmTryingToStartOcelot();
        ThenExceptionMessageShouldBe($"Unable to start Ocelot, errors are:{NL}FileValidationFailedError: Route '/laura' has downstream hosts with braces which are not alias references: '{{ServiceA}}.internal'! An alias must be the whole Host value, for example '{{ServiceA}}'.{NL}");
    }

    private async Task WhenIAmTryingToStartOcelot()
        => _ex = await Task.Run(GivenOcelotIsRunning).ShouldThrowAsync<Exception>();

    private void ThenExceptionMessageShouldBe(string expected)
    {
        _ex.ShouldNotBeNull();
        _ex.Message.ShouldBe(expected);
    }
}
