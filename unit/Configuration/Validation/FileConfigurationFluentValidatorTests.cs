using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ocelot.Configuration;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Validator;
using Ocelot.Logging;
using Ocelot.QualityOfService;
using Ocelot.Responses;
using Ocelot.ServiceDiscovery;
using Ocelot.UnitTests.Requester;
using Ocelot.Values;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace Ocelot.UnitTests.Configuration.Validation;

public class FileConfigurationFluentValidatorTests : UnitTest
{
    private const string MissingServiceDiscoveryProviderMessage = "Unable to start Ocelot, errors are: Unable to start Ocelot because either a Route or GlobalConfiguration are using ServiceDiscoveryOptions but no matching ServiceDiscoveryFinderDelegate has been registered in dependency injection container. Are you missing a package like Ocelot.Discovery.Consul and services.AddConsul(), or the package and registration for your configured service discovery provider?";

    private FileConfigurationFluentValidator _configurationValidator;
    private FileConfiguration _fileConfiguration;
    private Response<ConfigurationValidationResult> _result;
    private IServiceProvider _provider;
    private readonly ServiceCollection _services;
    private readonly Mock<IAuthenticationSchemeProvider> _authProvider;
    private readonly FileAuthenticationOptionsValidator _fileAuthOptsValidator;

    public FileConfigurationFluentValidatorTests()
    {
        _services = new ServiceCollection();
        _authProvider = new Mock<IAuthenticationSchemeProvider>();
        _fileAuthOptsValidator = new FileAuthenticationOptionsValidator(_authProvider.Object);
        _provider = _services.BuildServiceProvider(true);

        // TODO Replace with mocks
        _configurationValidator = new FileConfigurationFluentValidator(
            _provider,
            new(new HostAndPortValidator(), new FileQoSOptionsFluentValidator(_provider), _fileAuthOptsValidator),
            new(new FileQoSOptionsFluentValidator(_provider), _fileAuthOptsValidator));
    }

    [Fact]
    public async Task Configuration_is_valid_with_registered_dynamic_routing_type()
    {
        var configuration = new FileConfiguration
        {
            GlobalConfiguration = new()
            {
                DynamicRouting = new(nameof(MultipleSegmentUrlPathDynamicRouter)),
            },
        };
        GivenAConfiguration(configuration);

        await WhenIValidateTheConfiguration();

        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_valid_with_fully_qualified_dynamic_routing_type()
    {
        var configuration = new FileConfiguration
        {
            GlobalConfiguration = new()
            {
                DynamicRouting = new(typeof(MultipleSegmentUrlPathDynamicRouter).FullName),
            },
        };
        GivenAConfiguration(configuration);

        await WhenIValidateTheConfiguration();

        ThenTheResultIsValid();
    }

    [Theory]
    [InlineData("MissingDynamicRouter")]
    [InlineData(nameof(IUrlPathDynamicRouting))]
    [InlineData(nameof(DynamicRouterDispatcher))]
    public async Task Configuration_is_invalid_with_unknown_dynamic_routing_type(string router)
    {
        var configuration = new FileConfiguration
        {
            GlobalConfiguration = new()
            {
                DynamicRouting = new(router),
            },
        };
        GivenAConfiguration(configuration);

        await WhenIValidateTheConfiguration();

        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0,
            $"DynamicRouting.Router '{router}' must be a concrete IDynamicRouting type name in Ocelot.ServiceDiscovery or a fully qualified type name.");
    }

    [Fact]
    public async Task Configuration_is_invalid_without_dynamic_routing_type()
    {
        var configuration = new FileConfiguration
        {
            GlobalConfiguration = new()
            {
                DynamicRouting = new(),
            },
        };
        GivenAConfiguration(configuration);

        await WhenIValidateTheConfiguration();

        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0,
            "DynamicRouting.Router is required when DynamicRouting is configured.");
    }

    [Fact]
    public async Task Configuration_is_invalid_if_service_fabric_is_used_without_a_registered_feature()
    {
        // Arrange
        var route = GivenServiceDiscoveryRoute();
        var configuration = GivenAConfiguration(route);
        configuration.GlobalConfiguration.ServiceDiscoveryProvider = GivenDefaultServiceDiscoveryProvider();
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
    }

    [Fact]
    public async Task Configuration_is_valid_if_service_discovery_options_specified_and_has_service_discovery_handler()
    {
        // Arrange
        var route = GivenServiceDiscoveryRoute();
        var configuration = GivenAConfiguration(route);
        configuration.GlobalConfiguration.ServiceDiscoveryProvider = GivenDefaultServiceDiscoveryProvider();
        configuration.GlobalConfiguration.ServiceDiscoveryProvider.Type = "FakeServiceDiscoveryProvider";
        GivenAConfiguration(configuration);
        GivenAServiceDiscoveryHandler();

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_valid_if_service_discovery_options_specified_dynamically_and_has_service_discovery_handler()
    {
        // Arrange
        var configuration = new FileConfiguration();
        configuration.GlobalConfiguration.ServiceDiscoveryProvider = GivenDefaultServiceDiscoveryProvider();
        configuration.GlobalConfiguration.ServiceDiscoveryProvider.Type = "FakeServiceDiscoveryProvider";
        GivenAConfiguration(configuration);
        GivenAServiceDiscoveryHandler();

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_invalid_if_service_discovery_options_specified_but_no_service_discovery_handler()
    {
        // Arrange
        var route = GivenServiceDiscoveryRoute();
        var configuration = GivenAConfiguration(route);
        configuration.GlobalConfiguration.ServiceDiscoveryProvider = GivenDefaultServiceDiscoveryProvider();
        configuration.GlobalConfiguration.ServiceDiscoveryProvider.Type = "FakeServiceDiscoveryProvider";
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorIs<FileValidationFailedError>();
        ThenTheErrorMessageAtPositionIs(0, MissingServiceDiscoveryProviderMessage);
    }

    [Fact]
    public async Task Configuration_is_invalid_if_service_discovery_options_specified_dynamically_but_service_discovery_handler()
    {
        // Arrange
        var configuration = new FileConfiguration();
        configuration.GlobalConfiguration.ServiceDiscoveryProvider = GivenDefaultServiceDiscoveryProvider();
        configuration.GlobalConfiguration.ServiceDiscoveryProvider.Type = "FakeServiceDiscoveryProvider";
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorIs<FileValidationFailedError>();
        ThenTheErrorMessageAtPositionIs(0, MissingServiceDiscoveryProviderMessage);
    }

    [Fact]
    public async Task Configuration_is_invalid_if_service_discovery_options_specified_but_no_service_discovery_handler_with_matching_name()
    {
        // Arrange
        var route = GivenServiceDiscoveryRoute();
        var configuration = GivenAConfiguration(route);
        configuration.GlobalConfiguration.ServiceDiscoveryProvider = GivenDefaultServiceDiscoveryProvider();
        configuration.GlobalConfiguration.ServiceDiscoveryProvider.Type = "consul";
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();
        GivenAServiceDiscoveryHandler();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorIs<FileValidationFailedError>();
        ThenTheErrorMessageAtPositionIs(0, MissingServiceDiscoveryProviderMessage);
    }

    [Fact]
    [Trait("PR", "2435")] // https://github.com/ThreeMammals/Ocelot/pull/2435
    public async Task Configuration_is_invalid_if_registered_service_discovery_handler_has_different_name()
    {
        // Arrange
        var route = GivenServiceDiscoveryRoute();
        var configuration = GivenAConfiguration(route);
        configuration.GlobalConfiguration.ServiceDiscoveryProvider = GivenDefaultServiceDiscoveryProvider();
        GivenAConfiguration(configuration);
        GivenAServiceDiscoveryHandler("Consul");

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, MissingServiceDiscoveryProviderMessage);
    }

    [Fact]
    public async Task Configuration_is_valid_if_qos_options_specified_and_has_qos_handler()
    {
        // Arrange
        var route = GivenDefaultRoute("/laura", "/", key: "Laura");
        route.QoSOptions = new FileQoSOptions
        {
            TimeoutValue = 1,
            ExceptionsAllowedBeforeBreaking = 1,
        };
        GivenAConfiguration(route);
        GivenAQoSHandler();

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_valid_if_qos_options_specified_globally_and_has_qos_handler()
    {
        // Arrange
        var route = GivenDefaultRoute("/laura", "/", key: "Laura");
        var configuration = GivenAConfiguration(route);
        configuration.GlobalConfiguration.QoSOptions = new()
        {
            TimeoutValue = 1,
            ExceptionsAllowedBeforeBreaking = 1,
        };
        GivenAConfiguration(configuration);
        GivenAQoSHandler();

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_invalid_if_qos_options_specified_but_no_qos_handler()
    {
        // Arrange
        var route = GivenDefaultRoute("/laura", "/", key: "Laura");
        route.QoSOptions = new FileQoSOptions
        {
            Timeout = 1,
            MinimumThroughput = 1,
        };
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorIs<FileValidationFailedError>();
        ThenTheErrorMessageAtPositionIs(0, "Unable to start Ocelot because either a Route or GlobalConfiguration is using QoSOptions, but no QosDelegatingHandlerDelegate has been registered in the dependency injection container. Are you missing an external package like Ocelot.QualityOfService.Polly (and calling AddPolly()), or the built-in QoS support (via AddQualityOfService())?");
    }

    [Fact]
    public async Task Configuration_is_invalid_if_qos_options_specified_globally_but_no_qos_handler()
    {
        // Arrange
        var route = GivenDefaultRoute("/laura", "/", key: "Laura");
        var configuration = GivenAConfiguration(route);
        configuration.GlobalConfiguration.QoSOptions = new()
        {
            Timeout = 1,
            MinimumThroughput = 1,
        };
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorIs<FileValidationFailedError>();
        ThenTheErrorMessageAtPositionIs(0, "Unable to start Ocelot because either a Route or GlobalConfiguration is using QoSOptions, but no QosDelegatingHandlerDelegate has been registered in the dependency injection container. Are you missing an external package like Ocelot.QualityOfService.Polly (and calling AddPolly()), or the built-in QoS support (via AddQualityOfService())?");
    }

    [Fact]
    public async Task Configuration_is_valid_if_aggregates_are_valid()
    {
        // Arrange
        var route = GivenDefaultRoute("/laura", "/", key: "Laura");
        var route2 = GivenDefaultRoute("/tom", "/", key: "Tom");
        var configuration = GivenAConfiguration(route, route2);
        configuration.Aggregates = new()
        {
            new()
            {
                UpstreamPathTemplate = "/",
                UpstreamHost = "localhost",
                RouteKeys = ["Tom", "Laura"],
            },
        };
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_invalid_if_aggregates_are_duplicate_of_routes()
    {
        // Arrange
        var route = GivenDefaultRoute("/laura", "/", key: "Laura");
        var route2 = GivenDefaultRoute("/tom", "/", key: "Tom", upstreamHost: "localhost");
        var configuration = GivenAConfiguration(route, route2);
        configuration.Aggregates = new()
        {
            new()
            {
                UpstreamPathTemplate = "/tom",
                UpstreamHost = "localhost",
                RouteKeys = ["Tom", "Laura"],
            },
        };
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "route /tom has duplicate aggregate");
    }

    [Fact]
    public async Task Configuration_is_valid_if_aggregates_are_not_duplicate_of_routes()
    {
        // Arrange
        var route = GivenDefaultRoute("/laura", "/", key: "Laura");
        var route2 = GivenDefaultRoute("/tom", "/", key: "Tom");
        route2.UpstreamHttpMethod.Add("Post");
        var configuration = GivenAConfiguration(route, route2);
        configuration.Aggregates = new()
        {
            new()
            {
                UpstreamPathTemplate = "/tom",
                UpstreamHost = "localhost",
                RouteKeys = ["Tom", "Laura"],
            },
        };
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_invalid_if_aggregates_are_duplicate_of_aggregates()
    {
        // Arrange
        var route = GivenDefaultRoute("/laura", "/", key: "Laura");
        var route2 = GivenDefaultRoute("/lol", "/", key: "Tom");
        var configuration = GivenAConfiguration(route, route2);
        configuration.Aggregates = new()
        {
            new()
            {
                UpstreamPathTemplate = "/tom",
                UpstreamHost = "localhost",
                RouteKeys = ["Tom", "Laura"],
            },
            new()
            {
                UpstreamPathTemplate = "/tom",
                UpstreamHost = "localhost",
                RouteKeys = ["Tom", "Laura"],
            },
        };
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "aggregate /tom has duplicate aggregate");
    }

    [Fact]
    public async Task Configuration_is_invalid_if_routes_dont_exist_for_aggregate()
    {
        // Arrange
        var route = GivenDefaultRoute("/laura", "/", key: "Laura");
        var configuration = GivenAConfiguration(route);
        configuration.Aggregates = new()
        {
            new()
            {
                UpstreamPathTemplate = "/",
                UpstreamHost = "localhost",
                RouteKeys = ["Tom", "Laura"],
            },
        };
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "Routes for aggregateRoute / either do not exist or do not have correct ServiceName property");
    }

    [Fact]
    public async Task Configuration_is_invalid_if_aggregate_has_routes_with_specific_request_id_keys()
    {
        // Arrange
        var route = GivenDefaultRoute("/laura", "/", key: "Laura");
        var route2 = GivenDefaultRoute("/tom", "/", key: "Tom");
        route2.RequestIdKey = "should_fail";
        var configuration = GivenAConfiguration(route, route2);
        configuration.Aggregates = new()
        {
            new()
            {
                UpstreamPathTemplate = "/",
                UpstreamHost = "localhost",
                RouteKeys = ["Tom", "Laura"],
            },
        };
        GivenAConfiguration(configuration);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "aggregateRoute / contains Route with specific RequestIdKey, this is not possible with Aggregates");
    }

    [Fact]
    public async Task Configuration_is_invalid_if_scheme_in_downstream_or_upstream_template()
    {
        // Arrange
        GivenAConfiguration(GivenDefaultRoute("http://asdf.com", "http://www.bbc.co.uk/api/products/{productId}"));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorIs<FileValidationFailedError>();
        ThenTheErrorMessageAtPositionIs(0, "Downstream Path Template http://www.bbc.co.uk/api/products/{productId} doesnt start with forward slash");
        ThenTheErrorMessageAtPositionIs(1, "Downstream Path Template http://www.bbc.co.uk/api/products/{productId} contains double forward slash, Ocelot does not support this at the moment. Please raise an issue in GitHib if you need this feature.");
        ThenTheErrorMessageAtPositionIs(2, "Downstream Path Template http://www.bbc.co.uk/api/products/{productId} contains scheme");

        ThenTheErrorMessageAtPositionIs(3, "Upstream Path Template http://asdf.com contains double forward slash, Ocelot does not support this at the moment. Please raise an issue in GitHib if you need this feature.");
        ThenTheErrorMessageAtPositionIs(4, "Upstream Path Template http://asdf.com doesnt start with forward slash");
        ThenTheErrorMessageAtPositionIs(5, "Upstream Path Template http://asdf.com contains scheme");
    }

    [Fact]
    public async Task Configuration_is_valid_with_one_route()
    {
        // Arrange
        GivenAConfiguration(GivenDefaultRoute());

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_invalid_without_slash_prefix_downstream_path_template()
    {
        // Arrange
        GivenAConfiguration(GivenDefaultRoute("/asdf/", "api/products/"));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "Downstream Path Template api/products/ doesnt start with forward slash");
    }

    [Fact]
    public async Task Configuration_is_invalid_without_slash_prefix_upstream_path_template()
    {
        // Arrange
        GivenAConfiguration(GivenDefaultRoute("api/prod/", "/api/products/"));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "Upstream Path Template api/prod/ doesnt start with forward slash");
    }

    [Fact]
    public async Task Configuration_is_invalid_if_upstream_url_contains_forward_slash_then_another_forward_slash()
    {
        // Arrange
        GivenAConfiguration(GivenDefaultRoute("//api/prod/", "/api/products/"));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "Upstream Path Template //api/prod/ contains double forward slash, Ocelot does not support this at the moment. Please raise an issue in GitHib if you need this feature.");
    }

    [Fact]
    public async Task Configuration_is_invalid_if_downstream_url_contains_forward_slash_then_another_forward_slash()
    {
        // Arrange
        GivenAConfiguration(GivenDefaultRoute("/api/prod/", "//api/products/"));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "Downstream Path Template //api/products/ contains double forward slash, Ocelot does not support this at the moment. Please raise an issue in GitHib if you need this feature.");
    }

    [Fact]
    public async Task Configuration_is_valid_with_valid_authentication_provider()
    {
        // Arrange
        var route = GivenDefaultRoute();
        route.AuthenticationOptions = new() { AuthenticationProviderKey = "Test" };
        GivenAConfiguration(route);
        GivenTheAuthSchemeExists("Test");

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_invalid_with_invalid_authentication_provider()
    {
        // Arrange
        var route = GivenDefaultRoute();
        route.AuthenticationOptions = new FileAuthenticationOptions()
        {
            AuthenticationProviderKey = "Test",
            AuthenticationProviderKeys = new string[] { "Test #1", "Test #2" },
        };
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "AuthenticationOptions: AllowAnonymous:False,AllowedScopes:[],AuthenticationProviderKey:'Test',AuthenticationProviderKeys:['Test #1','Test #2'] is unsupported authentication provider");
    }

    [Fact]
    public async Task Configuration_is_not_valid_with_duplicate_routes_all_verbs()
    {
        // Arrange
        var route = GivenDefaultRoute();
        var duplicate = GivenDefaultRoute(null, "/www/test/");
        GivenAConfiguration(route, duplicate);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "route /asdf/ has duplicate");
    }

    [Fact]
    public async Task Configuration_is_valid_with_duplicate_routes_all_verbs_but_different_hosts()
    {
        // Arrange
        var route = GivenDefaultRoute(null, null, upstreamHost: "host1");
        var duplicate = GivenDefaultRoute(null, "/www/test/", upstreamHost: "host2");
        GivenAConfiguration(route, duplicate);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_not_valid_with_duplicate_routes_specific_verbs()
    {
        // Arrange
        var route = GivenDefaultRoute();
        var duplicate = GivenDefaultRoute(null, "/www/test/");
        duplicate.UpstreamHttpMethod = [HttpMethods.Get];
        GivenAConfiguration(route, duplicate);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "route /asdf/ has duplicate");
    }

    [Fact]
    public async Task Configuration_is_valid_with_duplicate_routes_different_verbs()
    {
        // Arrange
        var route = GivenDefaultRoute(); // "Get" verb is inside
        var duplicate = GivenDefaultRoute(null, "/www/test/");
        duplicate.UpstreamHttpMethod = [HttpMethods.Post];
        GivenAConfiguration(route, duplicate);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_not_valid_with_duplicate_routes_with_duplicated_upstreamhosts()
    {
        // Arrange
        var route = GivenDefaultRoute(null, null, methods: [], upstreamHost: "upstreamhost");
        var duplicate = GivenDefaultRoute(null, "/www/test/", methods: [], upstreamHost: "upstreamhost");
        GivenAConfiguration(route, duplicate);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "route /asdf/ has duplicate");
    }

    [Fact]
    public async Task Configuration_is_valid_with_duplicate_routes_but_different_upstreamhosts()
    {
        // Arrange
        var route = GivenDefaultRoute(null, null, methods: [], upstreamHost: "upstreamhost111");
        var duplicate = GivenDefaultRoute(null, "/www/test/", methods: [], upstreamHost: "upstreamhost222");
        GivenAConfiguration(route, duplicate);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_valid_with_duplicate_routes_but_one_upstreamhost_is_not_set()
    {
        // Arrange
        var route = GivenDefaultRoute(null, null, methods: [], upstreamHost: "upstreamhost");
        var duplicate = GivenDefaultRoute(null, "/www/test/", methods: [], upstreamHost: null); // !
        GivenAConfiguration(route, duplicate);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_invalid_with_invalid_rate_limit_configuration()
    {
        // Arrange
        var route = GivenDefaultRoute();
        route.RateLimitOptions = new FileRateLimitByHeaderRule
        {
            Period = "1x",
            EnableRateLimiting = true,
        };
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "RateLimitOptions.Period does not contain integer then ms (millisecond), s (second), m (minute), h (hour), d (day) e.g. 1m for 1 minute period");
    }

    [Fact]
    public async Task Configuration_is_valid_with_valid_rate_limit_configuration()
    {
        // Arrange
        var route = GivenDefaultRoute();
        route.RateLimitOptions = new FileRateLimitByHeaderRule
        {
            Period = "1d",
            EnableRateLimiting = true,
        };
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_invalid_with_using_service_discovery_without_a_registered_provider()
    {
        // Arrange
        var route = GivenServiceDiscoveryRoute();
        var config = GivenAConfiguration(route);
        config.GlobalConfiguration.ServiceDiscoveryProvider = null;
        GivenAConfiguration(config);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
    }

    private const string Empty = "";

    [Theory]
    [InlineData(null)]
    [InlineData(Empty)]
    public async Task Configuration_is_invalid_when_not_using_service_discovery_and_host(string downstreamHost)
    {
        // Arrange
        var route = GivenDefaultRoute();
        route.DownstreamHostAndPorts[0].Host = downstreamHost;
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "When not using service discovery Host must be set on DownstreamHostAndPorts if you are not using Route.Host or Ocelot cannot find your service!");
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(Empty, true)]
    [InlineData("Test", false)]
    public async Task HaveServiceDiscoveryProviderRegistered_RouteServiceName_Validated(string serviceName, bool valid)
    {
        // Arrange
        var route = GivenDefaultRoute();
        route.ServiceName = serviceName;
        var config = GivenAConfiguration(route);
        config.GlobalConfiguration.ServiceDiscoveryProvider = null;

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        _result.Data.IsError.ShouldNotBe(valid);
        _result.Data.Errors.Count.ShouldBe(valid ? 0 : 1);
    }

    [Theory]
    [InlineData(false, null, false)]
    [InlineData(true, null, false)]
    [InlineData(true, "type", false)]
    [InlineData(true, "servicefabric", false)]
    public async Task HaveServiceDiscoveryProviderRegistered_ServiceDiscoveryProvider_Validated(bool create, string type, bool valid)
    {
        // Arrange
        var route = GivenServiceDiscoveryRoute();
        var config = GivenAConfiguration(route);
        var provider = create ? GivenDefaultServiceDiscoveryProvider() : null;
        config.GlobalConfiguration.ServiceDiscoveryProvider = provider;
        if (create && provider != null)
        {
            provider.Type = type;
        }

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        _result.Data.IsError.ShouldNotBe(valid);
        _result.Data.Errors.Count.ShouldBeGreaterThanOrEqualTo(valid ? 0 : 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HaveServiceDiscoveryProviderRegistered_ServiceDiscoveryFinderDelegates_Validated(bool hasDelegate)
    {
        // Arrange
        var valid = hasDelegate;
        var route = GivenServiceDiscoveryRoute();
        var config = GivenAConfiguration(route);
        config.GlobalConfiguration.ServiceDiscoveryProvider = null;
        if (hasDelegate)
        {
            GivenAServiceDiscoveryHandler();
        }

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        _result.Data.IsError.ShouldNotBe(valid);
        _result.Data.Errors.Count.ShouldBe(valid ? 0 : 1);
    }

    [Fact]
    public async Task Configuration_is_valid_when_not_using_service_discovery_and_host_is_set()
    {
        // Arrange
        var route = GivenDefaultRoute();
        route.DownstreamHostAndPorts = new()
        {
            new("bbc.co.uk", 123),
        };
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_valid_when_no_downstream_but_has_host_and_port()
    {
        // Arrange
        var route = GivenDefaultRoute();
        route.DownstreamHostAndPorts = new()
        {
            new("test", 123),
        };
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    public async Task Configuration_is_not_valid_when_no_host_and_port()
    {
        // Arrange
        var route = GivenDefaultRoute();
        route.DownstreamHostAndPorts = new();
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "When not using service discovery DownstreamHostAndPorts must be set and not empty or Ocelot cannot find your service!");
    }

    [Fact]
    public async Task Configuration_is_not_valid_when_host_and_port_is_empty()
    {
        // Arrange
        var route = GivenDefaultRoute();
        route.DownstreamHostAndPorts = new()
        {
            new(),
        };
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "When not using service discovery Host must be set on DownstreamHostAndPorts if you are not using Route.Host or Ocelot cannot find your service!");
    }

    [Fact]
    [Trait("PR", "1312")]
    [Trait("Feat", "360")]
    public async Task Configuration_is_not_valid_when_upstream_headers_the_same()
    {
        // Arrange
        var route1 = GivenRouteWithUpstreamHeaderTemplates("/asdf/", "/api/products/", new()
                        {
                            { "header1", "value1" },
                            { "header2", "value2" },
                        });
        var route2 = GivenRouteWithUpstreamHeaderTemplates("/asdf/", "/www/test/", new()
                        {
                            { "header2", "value2" },
                            { "header1", "value1" },
                        });
        GivenAConfiguration(route1, route2);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "route /asdf/ has duplicate");
    }

    [Fact]
    [Trait("PR", "1312")]
    [Trait("Feat", "360")]
    public async Task Configuration_is_valid_when_upstream_headers_not_the_same()
    {
        // Arrange
        var route1 = GivenRouteWithUpstreamHeaderTemplates("/asdf/", "/api/products/", new()
                        {
                            { "header1", "value1" },
                            { "header2", "value2" },
                        });
        var route2 = GivenRouteWithUpstreamHeaderTemplates("/asdf/", "/www/test/", new()
                        {
                            { "header2", "value2" },
                            { "header1", "valueDIFFERENT" },
                        });
        GivenAConfiguration(route1, route2);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    [Trait("PR", "1312")]
    [Trait("Feat", "360")]
    public async Task Configuration_is_valid_when_upstream_headers_count_not_the_same()
    {
        // Arrange
        var route1 = GivenRouteWithUpstreamHeaderTemplates("/asdf/", "/api/products/", new()
                        {
                            { "header1", "value1" },
                            { "header2", "value2" },
                        });
        var route2 = GivenRouteWithUpstreamHeaderTemplates("/asdf/", "/www/test/", new()
                        {
                            { "header2", "value2" },
                        });
        GivenAConfiguration(route1, route2);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    [Trait("PR", "1312")]
    [Trait("Feat", "360")]
    public async Task Configuration_is_valid_when_one_upstream_headers_empty_and_other_not_empty()
    {
        // Arrange
        var route1 = GivenRouteWithUpstreamHeaderTemplates("/asdf/", "/api/products/", new()
                        {
                            { "header1", "value1" },
                            { "header2", "value2" },
                        });
        var route2 = GivenRouteWithUpstreamHeaderTemplates("/asdf/", "/www/test/", new());
        GivenAConfiguration(route1, route2);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Theory]
    [Trait("PR", "1927")]
    [InlineData("/foo/{bar}/foo", "/yahoo/foo/{bar}")] // valid
    [InlineData("/foo/{bar}/{foo}", "/yahoo/{foo}/{bar}")] // valid
    [InlineData("/foo/{bar}/{bar}", "/yahoo/foo/{bar}", "UpstreamPathTemplate '/foo/{bar}/{bar}' has duplicated placeholder")] // invalid
    [InlineData("/foo/{bar}/{bar}", "/yahoo/{foo}/{bar}", "UpstreamPathTemplate '/foo/{bar}/{bar}' has duplicated placeholder")] // invalid
    [InlineData("/yahoo/foo/{bar}", "/foo/{bar}/foo")] // valid
    [InlineData("/yahoo/{foo}/{bar}", "/foo/{bar}/{foo}")] // valid
    [InlineData("/yahoo/foo/{bar}", "/foo/{bar}/{bar}", "DownstreamPathTemplate '/foo/{bar}/{bar}' has duplicated placeholder")] // invalid
    [InlineData("/yahoo/{foo}/{bar}", "/foo/{bar}/{bar}", "DownstreamPathTemplate '/foo/{bar}/{bar}' has duplicated placeholder")] // invalid
    public async Task IsPlaceholderNotDuplicatedIn_RuleForFileRoute_PathTemplatePlaceholdersAreValidated(string upstream, string downstream, params string[] expected)
    {
        // Arrange
        var route = GivenDefaultRoute(upstream, downstream);
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenThereAreErrors(expected.Length > 0);
        ThenTheErrorMessagesAre(expected);
    }

    [Theory]
    [Trait("PR", "1927")]
    [Trait("Bug", "683")]
    [InlineData("/foo/bar/{everything}/{everything}", "/bar/{everything}", "foo", "UpstreamPathTemplate '/foo/bar/{everything}/{everything}' has duplicated placeholder")]
    [InlineData("/foo/bar/{everything}/{everything}", "/bar/{everything}/{everything}", "foo", "UpstreamPathTemplate '/foo/bar/{everything}/{everything}' has duplicated placeholder", "DownstreamPathTemplate '/bar/{everything}/{everything}' has duplicated placeholder")]
    public async Task Configuration_is_invalid_when_placeholder_is_used_twice_in_upstream_path_template(string upstream, string downstream, string host, params string[] expected)
    {
        // Arrange
        var route = GivenDefaultRoute(upstream, downstream, upstreamHost: host);
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre(expected);
    }

    [Theory]
    [Trait("PR", "1927")]
    [Trait("Bug", "683")]
    [InlineData("/foo/bar/{everything}", "/bar/{everything}/{everything}", "foo", "DownstreamPathTemplate '/bar/{everything}/{everything}' has duplicated placeholder")]
    [InlineData("/foo/bar/{everything}/{everything}", "/bar/{everything}/{everything}", "foo", "UpstreamPathTemplate '/foo/bar/{everything}/{everything}' has duplicated placeholder", "DownstreamPathTemplate '/bar/{everything}/{everything}' has duplicated placeholder")]
    public async Task Configuration_is_invalid_when_placeholder_is_used_twice_in_downstream_path_template(string upstream, string downstream, string host, params string[] expected)
    {
        // Arrange
        var route = GivenDefaultRoute(upstream, downstream, upstreamHost: host);
        GivenAConfiguration(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre(expected);
    }

    #region PR 2114
    [Fact]
    [Trait("PR", "2114")] // https://github.com/ThreeMammals/Ocelot/pull/2114
    [Trait("Feat", "842")] // https://github.com/ThreeMammals/Ocelot/issues/842
    public async Task Configuration_is_not_valid_if_specified_authentication_provider_is_not_registered()
    {
        const string key = "JwtLads";
        GivenConfigurationWithAuthenticationKey(key);
        await WhenIValidateTheConfiguration();
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "AuthenticationOptions: AllowAnonymous:False,AllowedScopes:[],AuthenticationProviderKey:'JwtLads',AuthenticationProviderKeys:[] is unsupported authentication provider");
    }

    [Fact]
    [Trait("PR", "2114")]
    [Trait("Feat", "842")]
    public async Task Configuration_is_valid_if_specified_authentication_provider_is_registered()
    {
        const string key = "JwtLads";
        GivenConfigurationWithAuthenticationKey(key);
        GivenTheAuthSchemeExists(key);
        await WhenIValidateTheConfiguration();
        ThenTheResultIsValid();
    }

    [Fact]
    [Trait("PR", "2114")]
    [Trait("Feat", "842")]
    public async Task Configuration_is_not_valid_if_one_authentication_provider_is_not_registered()
    {
        string[] keys = { "JwtLads", "other" };
        GivenConfigurationWithAuthenticationKeys(keys);
        await WhenIValidateTheConfiguration();
        ThenTheResultIsNotValid();
        ThenTheErrorMessageAtPositionIs(0, "AuthenticationOptions: AllowAnonymous:False,AllowedScopes:[],AuthenticationProviderKey:'',AuthenticationProviderKeys:['JwtLads','other'] is unsupported authentication provider");
    }

    [Fact]
    [Trait("PR", "2114")]
    [Trait("Feat", "842")]
    public async Task Configuration_is_valid_if_all_specified_authentication_provider_are_registered()
    {
        string[] keys = { "JwtLads", "other" };
        GivenConfigurationWithAuthenticationKeys(keys);
        GivenTheAuthSchemesExists(keys);
        await WhenIValidateTheConfiguration();
        ThenTheResultIsValid();
    }
    #endregion

    #region Feat 692: Downstream host aliases

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("{ServiceA}")]
    [InlineData("{servicea}")]
    [InlineData("{SERVICEB}")]
    public async Task Configuration_is_valid_when_downstream_host_alias_is_defined(string host)
    {
        // Arrange
        GivenAConfigurationWithHostAliases(GivenRouteWithHosts(host));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("{ServcieA}")] // a typo
    [InlineData("{Service A}")]
    [InlineData("{}")] // no name
    [InlineData("{ }")]
    public async Task Configuration_is_invalid_when_downstream_host_alias_is_not_defined(string host)
    {
        // Arrange
        GivenAConfigurationWithHostAliases(GivenRouteWithHosts(host));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre([$"Route '/asdf/' has undefined downstream host aliases: {host}! Aliases defined in GlobalConfiguration.DownstreamHosts: ServiceA, ServiceB."]);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("{ServiceA}", false)]
    [InlineData("{ServiceA}", true)]
    [InlineData("{}", false)]
    [InlineData("{ServiceA}.internal", false)]
    [InlineData(" {ServiceA}", true)]
    public async Task Configuration_is_valid_when_downstream_host_is_in_braces_but_no_aliases_are_defined(string host, bool hostsAreNull)
    {
        // Arrange: the configuration does not use aliases, so the host is validated as before they were introduced
        var config = GivenAConfiguration(GivenRouteWithHosts(host));
        if (hostsAreNull)
        {
            config.GlobalConfiguration.DownstreamHosts = null;
        }

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    [Trait("Feat", "692")]
    public async Task Configuration_is_invalid_when_route_has_many_undefined_downstream_host_aliases_and_all_of_them_are_reported_once()
    {
        // Arrange
        var route = GivenRouteWithHosts("{ServiceA}", "localhost", "{Unknown}", "{serviceb}", "{Unknown}", "{}");
        GivenAConfigurationWithHostAliases(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre(["Route '/asdf/' has undefined downstream host aliases: {Unknown}, {}! Aliases defined in GlobalConfiguration.DownstreamHosts: ServiceA, ServiceB."]);
    }

    [Fact]
    [Trait("Feat", "692")]
    public async Task Configuration_is_invalid_when_many_routes_have_undefined_downstream_host_aliases_and_each_route_is_reported()
    {
        // Arrange
        var route1 = GivenRouteWithHosts("{Unknown1}");
        var route2 = GivenRouteWithHosts("{ServiceA}");
        var route3 = GivenRouteWithHosts("{Unknown3}");
        (route1.UpstreamPathTemplate, route2.UpstreamPathTemplate, route3.UpstreamPathTemplate) = ("/1", "/2", "/3");
        GivenAConfigurationWithHostAliases(route1, route2, route3);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre(
        [
            "Route '/1' has undefined downstream host aliases: {Unknown1}! Aliases defined in GlobalConfiguration.DownstreamHosts: ServiceA, ServiceB.",
            "Route '/3' has undefined downstream host aliases: {Unknown3}! Aliases defined in GlobalConfiguration.DownstreamHosts: ServiceA, ServiceB.",
        ]);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("localhost")]
    [InlineData("orders.internal")]
    public async Task Configuration_is_valid_when_downstream_host_is_not_an_alias_reference(string host)
    {
        // Arrange
        GivenAConfigurationWithHostAliases(GivenRouteWithHosts(host));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("{Unknown}.internal")] // an alias must be the whole host
    [InlineData("{ServiceA}.internal")]
    [InlineData("{ServiceA}:8080")]
    [InlineData("{Unknown}{ServiceA}")]
    [InlineData("{ServiceA")]
    [InlineData("ServiceA}")]
    [InlineData(" {ServiceA}")]
    [InlineData("{ServiceA} ")]
    public async Task Configuration_is_invalid_when_downstream_host_has_braces_but_is_not_an_alias_reference(string host)
    {
        // Arrange: a host with braces is never a valid host, so it must be a reference when aliases are defined
        GivenAConfigurationWithHostAliases(GivenRouteWithHosts(host));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre([$"Route '/asdf/' has downstream hosts with braces which are not alias references: '{host}'! An alias must be the whole Host value, for example '{{ServiceA}}'."]);
    }

    [Fact]
    [Trait("Feat", "692")]
    public async Task Configuration_is_invalid_when_route_has_undefined_downstream_host_aliases_and_hosts_with_braces_and_both_are_reported()
    {
        // Arrange
        var route = GivenRouteWithHosts("{Unknown}", "{ServiceA}.internal", "localhost", "{ServiceA}", "{ServiceA}.internal", " {ServiceB}");
        GivenAConfigurationWithHostAliases(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre(
        [
            "Route '/asdf/' has undefined downstream host aliases: {Unknown}! Aliases defined in GlobalConfiguration.DownstreamHosts: ServiceA, ServiceB.",
            "Route '/asdf/' has downstream hosts with braces which are not alias references: '{ServiceA}.internal', ' {ServiceB}'! An alias must be the whole Host value, for example '{ServiceA}'.",
        ]);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("{Unknown}")]
    [InlineData("{Unknown}.internal")]
    public async Task Configuration_is_valid_when_downstream_host_alias_is_not_defined_but_service_discovery_is_used(string host)
    {
        // Arrange: hosts of the route are ignored when the service is discovered by its name
        var route = GivenRouteWithHosts(host);
        route.ServiceName = "test";
        var config = GivenAConfigurationWithHostAliases(route);
        config.GlobalConfiguration.ServiceDiscoveryProvider = null;
        GivenAServiceDiscoveryHandler();

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Fact]
    [Trait("Feat", "692")]
    public async Task Configuration_is_invalid_when_route_has_no_downstream_hosts_and_no_aliases_are_reported()
    {
        // Arrange: a route without hosts has no alias references to check
        var route = GivenDefaultRoute();
        route.DownstreamHostAndPorts = null;
        GivenAConfigurationWithHostAliases(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre(["When not using service discovery DownstreamHostAndPorts must be set and not empty or Ocelot cannot find your service!"]);
    }

    [Fact]
    [Trait("Feat", "692")]
    public async Task Configuration_validation_should_not_report_aliases_when_downstream_host_entry_is_null()
    {
        // Arrange
        var route = GivenRouteWithHosts("{ServiceA}");
        route.DownstreamHostAndPorts.Add(null);
        GivenAConfigurationWithHostAliases(route);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        _result.Data.Errors.ShouldNotContain(e => e.Message.Contains("aliases"));
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("localhost", 5005)]
    [InlineData("localhost", 0)] // the port is not set
    [InlineData("localhost", 65535)]
    [InlineData("SERVICE-A", 80)]
    [InlineData("my_service", 80)]
    [InlineData("host.docker.internal", 80)]
    [InlineData("service-a.my-namespace.svc.cluster.local", 80)]
    [InlineData("xn--bcher-kva.de", 443)]
    [InlineData("10.0.0.1", 8080)]
    [InlineData("::1", 8080)]
    [InlineData("[::1]", 8080)]
    public async Task Configuration_is_valid_when_downstream_host_alias_is_defined_by_host_name_or_ip_address(string host, int port)
    {
        // Arrange: the alias is validated even if no route refers to it
        var config = GivenAConfiguration(GivenDefaultRoute());
        config.GlobalConfiguration.DownstreamHosts.Add("ServiceA", new(host, port));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsValid();
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("http://localhost")] // the scheme is DownstreamScheme of the route
    [InlineData("https://localhost:5005")]
    [InlineData("localhost:5005")] // the port is Port of the alias
    [InlineData("localhost/api")]
    [InlineData("local host")]
    [InlineData("a..b")]
    [InlineData("{ServiceB}")] // an alias of an alias
    public async Task Configuration_is_invalid_when_downstream_host_alias_is_defined_by_neither_host_name_nor_ip_address(string host)
    {
        // Arrange
        var config = GivenAConfiguration(GivenDefaultRoute());
        config.GlobalConfiguration.DownstreamHosts.Add("ServiceA", new(host, 5005));
        config.GlobalConfiguration.DownstreamHosts.Add("ServiceB", new("localhost", 5006));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre([$"Downstream host alias 'ServiceA' in GlobalConfiguration.DownstreamHosts has Host '{host}' which is neither a host name nor an IP address! Set the port in Port of the alias and the scheme in DownstreamScheme of the route. An alias cannot refer to another alias."]);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData(null)]
    [InlineData(Empty)]
    [InlineData("  ")]
    public async Task Configuration_is_invalid_when_downstream_host_alias_has_no_host(string host)
    {
        // Arrange
        var config = GivenAConfiguration(GivenDefaultRoute());
        config.GlobalConfiguration.DownstreamHosts.Add("ServiceA", new(host, 5005));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre(["Downstream host alias 'ServiceA' in GlobalConfiguration.DownstreamHosts has no Host!"]);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData(-1)]
    [InlineData(65536)]
    [InlineData(int.MaxValue)]
    public async Task Configuration_is_invalid_when_downstream_host_alias_has_port_out_of_range(int port)
    {
        // Arrange
        var config = GivenAConfiguration(GivenDefaultRoute());
        config.GlobalConfiguration.DownstreamHosts.Add("ServiceA", new("localhost", port));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre([$"Downstream host alias 'ServiceA' in GlobalConfiguration.DownstreamHosts has Port {port} which is not between 0 and 65535!"]);
    }

    [Fact]
    [Trait("Feat", "692")]
    public async Task Configuration_is_invalid_when_downstream_host_alias_has_no_definition()
    {
        // Arrange: for example, the alias is written as a string "ServiceA": "localhost:5005"
        var config = GivenAConfiguration(GivenRouteWithHosts("{ServiceA}"));
        config.GlobalConfiguration.DownstreamHosts.Add("ServiceA", null);

        // Act
        await WhenIValidateTheConfiguration();

        // Assert: the route is not reported, because the alias is defined
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre(["Downstream host alias 'ServiceA' in GlobalConfiguration.DownstreamHosts has no definition! It must be an object, for example: \"ServiceA\": { \"Host\": \"localhost\", \"Port\": 5005 }."]);
    }

    [Fact]
    [Trait("Feat", "692")]
    public async Task Configuration_is_invalid_when_downstream_host_alias_is_defined_twice_with_names_in_different_case()
    {
        // Arrange
        var config = GivenAConfigurationWithHostAliases(GivenRouteWithHosts("{ServiceA}"));
        config.GlobalConfiguration.DownstreamHosts.Add("servicea", new("localhost", 5007));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre(["Downstream host alias 'servicea' in GlobalConfiguration.DownstreamHosts is already defined as 'ServiceA'! The names of aliases are not case-sensitive."]);
    }

    [Fact]
    [Trait("Feat", "692")]
    public async Task Configuration_is_invalid_when_many_downstream_host_aliases_are_wrong_and_each_alias_is_reported_once()
    {
        // Arrange
        var config = GivenAConfigurationWithHostAliases(GivenDefaultRoute());
        config.GlobalConfiguration.DownstreamHosts.Add("NoHostAndBadPort", new(Empty, -1));
        config.GlobalConfiguration.DownstreamHosts.Add("Url", new("http://localhost", 70_000));
        config.GlobalConfiguration.DownstreamHosts.Add("BadPort", new("localhost", 70_000));

        // Act
        await WhenIValidateTheConfiguration();

        // Assert: the first failed check of every alias
        ThenTheResultIsNotValid();
        ThenTheErrorMessagesAre(
        [
            "Downstream host alias 'NoHostAndBadPort' in GlobalConfiguration.DownstreamHosts has no Host!",
            "Downstream host alias 'Url' in GlobalConfiguration.DownstreamHosts has Host 'http://localhost' which is neither a host name nor an IP address! Set the port in Port of the alias and the scheme in DownstreamScheme of the route. An alias cannot refer to another alias.",
            "Downstream host alias 'BadPort' in GlobalConfiguration.DownstreamHosts has Port 70000 which is not between 0 and 65535!",
        ]);
    }

    private FileConfiguration GivenAConfigurationWithHostAliases(params FileRoute[] routes)
    {
        var config = GivenAConfiguration(routes);
        config.GlobalConfiguration.DownstreamHosts = new Dictionary<string, FileHostAndPort>
        {
            ["ServiceA"] = new("localhost", 5005),
            ["ServiceB"] = new("service-b.internal", 0),
        };
        return config;
    }

    private static FileRoute GivenRouteWithHosts(params string[] hosts)
    {
        var route = GivenDefaultRoute();
        route.DownstreamHostAndPorts = hosts.Select(host => new FileHostAndPort(host, 0)).ToList();
        return route;
    }
    #endregion

    private static FileRoute GivenDefaultRoute() => GivenDefaultRoute(null, null);
    private static FileRoute GivenDefaultRoute(string upstream, string downstream,
        string key = null, string[] methods = null, string upstreamHost = null) => new()
    {
        UpstreamHost = upstreamHost,
        UpstreamHttpMethod = methods is null || methods.Length == 0 ? [HttpMethods.Get] : [..methods],
        UpstreamPathTemplate = upstream ?? "/asdf/",
        DownstreamPathTemplate = downstream ?? "/api/products/",
        DownstreamHostAndPorts = new()
        {
            new("bbc.co.uk", 12345),
        },
        DownstreamScheme = Uri.UriSchemeHttp,
        Key = key,
    };

    private static FileRoute GivenServiceDiscoveryRoute() => new()
    {
        UpstreamHttpMethod = [HttpMethods.Get],
        UpstreamPathTemplate = "/laura",
        DownstreamPathTemplate = "/",
        DownstreamScheme = Uri.UriSchemeHttp,
        ServiceName = "test",
    };

    private static FileRoute GivenRouteWithUpstreamHeaderTemplates(string upstream, string downstream, Dictionary<string, string> templates) => new()
    {
        UpstreamPathTemplate = upstream,
        DownstreamPathTemplate = downstream,
        DownstreamHostAndPorts = new()
        {
            new("bbc.co.uk", 123),
        },
        UpstreamHttpMethod = [HttpMethods.Get],
        UpstreamHeaderTemplates = templates,
    };

    private void GivenAConfiguration(FileConfiguration fileConfiguration) => _fileConfiguration = fileConfiguration;

    private FileConfiguration GivenAConfiguration(params FileRoute[] routes)
    {
        var config = new FileConfiguration();
        config.Routes.AddRange(routes);
        _fileConfiguration = config;
        return config;
    }

    private void GivenConfigurationWithAuthenticationKey(string key)
    {
        _fileConfiguration = new FileConfiguration();
        _fileConfiguration.GlobalConfiguration.AuthenticationOptions.AuthenticationProviderKey = key;
    }

    private void GivenConfigurationWithAuthenticationKeys(string[] keys)
    {
        _fileConfiguration = new FileConfiguration();
        _fileConfiguration.GlobalConfiguration.AuthenticationOptions.AuthenticationProviderKeys = keys;
    }

    private static FileServiceDiscoveryProvider GivenDefaultServiceDiscoveryProvider() => new()
    {
        Scheme = Uri.UriSchemeHttps,
        Host = "localhost",
        Type = "ServiceFabric",
        Port = 8500,
    };

    private async Task WhenIValidateTheConfiguration()
        => _result = await _configurationValidator.IsValid(_fileConfiguration);

    private void ThenTheResultIsValid()
        => _result.Data.IsError.ShouldBeFalse();

    private void ThenTheResultIsNotValid()
        => _result.Data.IsError.ShouldBeTrue();

    private void ThenTheErrorIs<T>()
        => _result.Data.Errors[0].ShouldBeOfType<T>();

    private void ThenTheErrorMessageAtPositionIs(int index, string expected)
        => _result.Data.Errors[index].Message.ShouldBe(expected);

    private void ThenThereAreErrors(bool isError)
        => _result.Data.IsError.ShouldBe(isError);

    private void ThenTheErrorMessagesAre(IEnumerable<string> messages)
    {
        _result.Data.Errors.Count.ShouldBe(messages.Count());

        foreach (var msg in messages)
        {
            _result.Data.Errors.ShouldContain(e => e.Message == msg);
        }
    }

    private void GivenTheAuthSchemeExists(string name)
    {
        _authProvider.Setup(x => x.GetAllSchemesAsync()).ReturnsAsync(new List<AuthenticationScheme>
        {
            new(name, name, typeof(TestHandler)),
        });
    }

    private void GivenTheAuthSchemesExists(string[] names)
    {
        _authProvider.Setup(x => x.GetAllSchemesAsync()).ReturnsAsync(names.Select(n => new AuthenticationScheme(n, n, typeof(TestHandler))));
    }

    private void GivenAQoSHandler()
    {
        static DelegatingHandler Del(DownstreamRoute a, IHttpContextAccessor b, IOcelotLoggerFactory c) => new FakeDelegatingHandler();
        _services.AddSingleton((QosDelegatingHandlerDelegate)Del);
        _provider = _services.BuildServiceProvider(true);
        _configurationValidator = new FileConfigurationFluentValidator(
            _provider,
            new(new(), new(_provider), _fileAuthOptsValidator),
            new(new(_provider), _fileAuthOptsValidator));
    }

    private void GivenAServiceDiscoveryHandler(string providerName = null)
    {
        IServiceDiscoveryProvider del(IServiceProvider a, ServiceProviderConfiguration b, DownstreamRoute c)
            => new FakeServiceDiscoveryProvider(providerName ?? b.Type);
        _services.AddSingleton((ServiceDiscoveryFinderDelegate)del);
        _provider = _services.BuildServiceProvider(true);
        _configurationValidator = new FileConfigurationFluentValidator(
            _provider,
            new(new(), new(_provider), _fileAuthOptsValidator),
            new(new(_provider), _fileAuthOptsValidator));
    }

    private class FakeServiceDiscoveryProvider : IServiceDiscoveryProvider
    {
        public FakeServiceDiscoveryProvider(string name) => Name = name;

        public string Name { get; }

        public Task<IEnumerable<Service>> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IEnumerable<Service>>(new List<Service>());
    }

    private class TestOptions : AuthenticationSchemeOptions { }

    private class TestHandler : AuthenticationHandler<TestOptions>
    {
        // https://learn.microsoft.com/en-us/dotnet/core/compatibility/aspnet-core/8.0/isystemclock-obsolete
        // .NET 8.0: TimeProvider is now a settable property on the Options classes for the authentication and identity components.
        // It can be set directly or by registering a provider in the dependency injection container.
        public TestHandler(IOptionsMonitor<TestOptions> options, ILoggerFactory logger, UrlEncoder encoder) : base(options, logger, encoder)
        { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var principal = new ClaimsPrincipal();
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, new AuthenticationProperties(), Scheme.Name)));
        }
    }
}
