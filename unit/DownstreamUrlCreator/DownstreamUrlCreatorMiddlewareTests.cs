using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.DownstreamUrlCreator;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.ServiceFabric;
using Ocelot.Values;

namespace Ocelot.UnitTests.DownstreamUrlCreator;

public sealed class DownstreamUrlCreatorMiddlewareTests : UnitTest
{
    private readonly Mock<IDownstreamPathFormatter> _replacer;

    private DownstreamPath _downstreamPath;
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly DownstreamUrlCreatorMiddleware _middleware;
    private readonly RequestDelegate _next;
    private readonly HttpRequestMessage _request;
    private readonly DefaultHttpContext _httpContext;

    public DownstreamUrlCreatorMiddlewareTests()
    {
        _httpContext = new DefaultHttpContext();
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _loggerFactory.Setup(x => x.CreateLogger<DownstreamUrlCreatorMiddleware>()).Returns(_logger.Object);
        _replacer = new Mock<IDownstreamPathFormatter>();
        _request = new HttpRequestMessage(HttpMethod.Get, "https://my.url/abc/?q=123");
        _next = context => Task.CompletedTask;
        _middleware = new DownstreamUrlCreatorMiddleware(
            _next,
            _loggerFactory.Object,
            _replacer.Object);
        _replacer.Setup(x => x.Format(
                It.IsAny<DownstreamRequest>(),
                It.IsAny<DownstreamRoute>(),
                It.IsAny<IInternalConfiguration>(),
                It.IsAny<IReadOnlyList<PlaceholderNameAndValue>>(),
                It.IsAny<DownstreamPath>()))
            .Callback<DownstreamRequest, DownstreamRoute, IInternalConfiguration, IReadOnlyList<PlaceholderNameAndValue>, DownstreamPath>(
                (request, route, configuration, placeholders, path) =>
                {
                    var defaultFormatter = new DefaultDownstreamPathFormatter();
                    defaultFormatter.Format(request, route, configuration, placeholders, path);
                    if (ServiceFabricServiceDiscoveryProvider.Type.Equals(
                            configuration.ServiceProviderConfiguration.Type,
                            StringComparison.OrdinalIgnoreCase)
                        && route.UseServiceDiscovery)
                    {
                        var serviceName = defaultFormatter.Replace(route.ServiceName, placeholders);
                        request.AbsolutePath = $"/{serviceName.Value}{request.AbsolutePath}";
                    }
                });
    }
    [Fact]
    public async Task Should_replace_scheme_and_path()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("any old string")
            .WithUpstreamHttpMethod(["Get"])
            .WithDownstreamScheme("https")
            .Build();
        var config = new ServiceProviderConfigurationBuilder()
            .Build();
        GivenTheDownStreamRouteIs(new Route(downstreamRoute, HttpMethod.Get));
        GivenTheDownstreamRequestUriIs("http://my.url/abc?q=123");
        GivenTheServiceProviderConfigIs(config);
        GivenTheUrlReplacerWillReturn("/api/products/1");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("https://my.url:80/api/products/1?q=123");
        ThenTheQueryStringIs("?q=123");
    }
    [Fact]
    [Trait("PR", "1198")]
    public async Task Should_use_downstream_route_template_when_route_is_not_available()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/products")
            .WithUpstreamHttpMethod(["Get"])
            .Build();
        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
        _httpContext.Items.UpsertTemplatePlaceholderNameAndValues([]);
        GivenTheDownstreamRequestUriIs("http://my.url/abc?q=123");
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        GivenTheUrlReplacerWillReturn("/api/products");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("http://my.url:80/api/products?q=123");
    }

    [Fact]
    public async Task ShouldThrowNotSupportedException_WhenReplacerReturnedEmpty()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/" + TestName())
            .WithUpstreamHttpMethod(["Get"])
            .WithDownstreamScheme("https")
            .Build();
        var config = new ServiceProviderConfigurationBuilder()
            .Build();
        GivenTheDownStreamRouteIs(new Route(downstreamRoute, HttpMethod.Get));
        GivenTheDownstreamRequestUriIs("http://my.url/abc?q=123");
        GivenTheServiceProviderConfigIs(config);
        GivenTheUrlReplacerWillReturn("/api/products/1");
        _downstreamPath = new DownstreamPath(string.Empty);
        _replacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<IReadOnlyList<PlaceholderNameAndValue>>()))
            .Returns(_downstreamPath);

        // Act, Assert
        var ex = await Assert.ThrowsAsync<NotSupportedException>(() => _middleware.Invoke(_httpContext));
        Assert.Equal("IDownstreamPathFormatterProxy returned an empty DownstreamPath for the route /ShouldThrowNotSupportedException_WhenReplacerReturnedEmpty.", ex.Message);
    }

    [Fact]
    [Trait("Feat", "467")]
    public async Task Should_replace_query_string()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/units/{subscriptionId}/{unitId}/updates")
            .WithUpstreamHttpMethod(new List<string> { "Get" })
            .WithDownstreamScheme("https")
            .Build();
        var config = new ServiceProviderConfigurationBuilder()
            .Build();
        var route = new Route(downstreamRoute,
            placeholders: [
                new("{subscriptionId}", "1"),
                new("{unitId}", "2"),
            ]);
        GivenTheDownStreamRouteIs(route);
        GivenTheDownstreamRequestUriIs("http://localhost:5000/api/subscriptions/1/updates?unitId=2");
        GivenTheServiceProviderConfigIs(config);
        GivenTheUrlReplacerWillReturn("api/units/1/2/updates");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("https://localhost:5000/api/units/1/2/updates");
        ThenTheQueryStringIs(string.Empty);
    }

    [Fact]
    [Trait("Feat", "467")]
    public async Task Should_replace_query_string_but_leave_non_placeholder_queries()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/units/{subscriptionId}/{unitId}/updates")
            .WithUpstreamHttpMethod(new List<string> { "Get" })
            .WithDownstreamScheme("https")
            .Build();
        var config = new ServiceProviderConfigurationBuilder()
            .Build();
        GivenTheDownStreamRouteIs(new(
            downstreamRoute,
            placeholders: [
                new("{subscriptionId}", "1"),
                new("{unitId}", "2"),
            ]));
        GivenTheDownstreamRequestUriIs("http://localhost:5000/api/subscriptions/1/updates?unitId=2&productId=2"); // unitId is the first
        GivenTheServiceProviderConfigIs(config);
        GivenTheUrlReplacerWillReturn("api/units/1/2/updates");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("https://localhost:5000/api/units/1/2/updates?productId=2");
        ThenTheQueryStringIs("?productId=2");
    }

    [Fact]
    [Trait("Bug", "1288")]
    public async Task Should_replace_query_string_but_leave_non_placeholder_queries_2()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/units/{subscriptionId}/{unitId}/updates")
            .WithUpstreamHttpMethod(new List<string> { "Get" })
            .WithDownstreamScheme("https")
            .Build();
        var config = new ServiceProviderConfigurationBuilder()
            .Build();
        GivenTheDownStreamRouteIs(new(
            downstreamRoute,
            placeholders: [
                new("{subscriptionId}", "1"),
                new("{unitId}", "2"),
            ]));
        GivenTheDownstreamRequestUriIs("http://localhost:5000/api/subscriptions/1/updates?productId=2&unitId=2"); // unitId is the second
        GivenTheServiceProviderConfigIs(config);
        GivenTheUrlReplacerWillReturn("api/units/1/2/updates");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("https://localhost:5000/api/units/1/2/updates?productId=2");
        ThenTheQueryStringIs("?productId=2");
    }

    [Fact]
    [Trait("Feat", "467")]
    public async Task Should_replace_query_string_exact_match()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/units/{subscriptionId}/{unitId}/updates/{unitIdIty}")
            .WithUpstreamHttpMethod(new List<string> { "Get" })
            .WithDownstreamScheme("https")
            .Build();
        var config = new ServiceProviderConfigurationBuilder()
            .Build();
        GivenTheDownStreamRouteIs(new(
            downstreamRoute,
            placeholders: [
                new("{subscriptionId}", "1"),
                new("{unitId}", "2"),
                new("{unitIdIty}", "3"),
            ]));
        GivenTheDownstreamRequestUriIs("http://localhost:5000/api/subscriptions/1/updates?unitId=2?unitIdIty=3");
        GivenTheServiceProviderConfigIs(config);
        GivenTheUrlReplacerWillReturn("api/units/1/2/updates/3");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("https://localhost:5000/api/units/1/2/updates/3");
        ThenTheQueryStringIs(string.Empty);
    }

    [Fact]
    public async Task Should_not_create_service_fabric_url()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("any old string")
            .WithUpstreamHttpMethod(new List<string> { "Get" })
            .WithDownstreamScheme("https")
            .Build();
        var config = new ServiceProviderConfigurationBuilder()
            .WithType("ServiceFabric")
            .WithHost("localhost")
            .WithPort(19081)
            .Build();
        GivenTheDownStreamRouteIs(new(downstreamRoute, HttpMethod.Get));
        GivenTheDownstreamRequestUriIs("http://my.url/abc?q=123");
        GivenTheServiceProviderConfigIs(config);
        GivenTheUrlReplacerWillReturn("/api/products/1");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("https://my.url:80/api/products/1?q=123");
    }

    [Fact]
    public async Task Should_create_service_fabric_url()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamScheme("http")
            .WithServiceName("Ocelot/OcelotApp")
            .Build();
        var route = new Route(downstreamRoute)
        {
            DownstreamPathTemplate = new("/api/products/{id}"),
        };
        var config = new ServiceProviderConfigurationBuilder()
            .WithType("ServiceFabric")
            .WithHost("localhost")
            .WithPort(19081)
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheServiceProviderConfigIs(config);
        GivenTheDownstreamRequestUriIs("http://localhost:19081");
        GivenTheUrlReplacerWillReturnSequence("/api/products/1", "Ocelot/OcelotApp");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("http://localhost:19081/Ocelot/OcelotApp/api/products/1");
    }

    [Fact]
    public async Task Should_create_service_fabric_url_with_query_string_for_stateless_service()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamScheme("http")
            .WithServiceName("Ocelot/OcelotApp")
            .Build();
        var route = new Route(downstreamRoute)
        {
            DownstreamPathTemplate = new("/api/products/{id}"),
        };
        var config = new ServiceProviderConfigurationBuilder()
            .WithType("ServiceFabric")
            .WithHost("localhost")
            .WithPort(19081)
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheServiceProviderConfigIs(config);
        GivenTheDownstreamRequestUriIs("http://localhost:19081?Tom=test&laura=1");
        GivenTheUrlReplacerWillReturnSequence("/api/products/1", "Ocelot/OcelotApp");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("http://localhost:19081/Ocelot/OcelotApp/api/products/1?Tom=test&laura=1");
    }

    [Fact]
    public async Task Should_create_service_fabric_url_with_query_string_for_stateful_service()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamScheme("http")
            .WithServiceName("Ocelot/OcelotApp")
            .Build();
        var route = new Route(downstreamRoute)
        {
            DownstreamPathTemplate = new("/api/products/{id}"),
        };
        var config = new ServiceProviderConfigurationBuilder()
            .WithType("ServiceFabric")
            .WithHost("localhost")
            .WithPort(19081)
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheServiceProviderConfigIs(config);
        GivenTheDownstreamRequestUriIs("http://localhost:19081?PartitionKind=test&PartitionKey=1");
        GivenTheUrlReplacerWillReturnSequence("/api/products/1", "Ocelot/OcelotApp");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("http://localhost:19081/Ocelot/OcelotApp/api/products/1?PartitionKind=test&PartitionKey=1");
    }

    [Fact]
    public async Task Should_create_service_fabric_url_with_version_from_upstream_path_template()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamScheme("http")
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder().WithOriginalValue("/products").Build())
            .WithServiceName("Service_1.0/Api")
            .Build();
        var route = new Route(downstreamRoute)
        {
            DownstreamPathTemplate = new("/products"),
        };
        var config = new ServiceProviderConfigurationBuilder()
            .WithType("ServiceFabric")
            .WithHost("localhost")
            .WithPort(19081)
            .Build();
        GivenTheDownStreamRouteIs(route);
        GivenTheServiceProviderConfigIs(config);
        GivenTheDownstreamRequestUriIs("http://localhost:19081?PartitionKind=test&PartitionKey=1");
        GivenTheUrlReplacerWillReturnSequence("/products", "Service_1.0/Api");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("http://localhost:19081/Service_1.0/Api/products?PartitionKind=test&PartitionKey=1");
    }

    [Fact]
    [Trait("Bug", "473")]
    public async Task Should_not_remove_additional_query_parameter_when_placeholder_and_parameter_names_are_different()
    {
        // Arrange
        var methods = new List<string> { "Post", "Get" };
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder()
                .WithOriginalValue("/uc/Authorized/{servak}/{action}").Build())
            .WithDownstreamPathTemplate("/Authorized/{action}?server={servak}")
            .WithUpstreamHttpMethod(methods)
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        GivenTheDownStreamRouteIs(new(
            downstreamRoute,
            placeholders:
            [
                new("{action}", "1"),
                new("{servak}", "2"),
            ]));
        GivenTheDownstreamRequestUriIs("http://localhost:5000/uc/Authorized/2/1/refresh?refreshToken=123456789");
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        GivenTheUrlReplacerWillReturn("/Authorized/1?server=2");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("http://localhost:5000/Authorized/1?server=2&refreshToken=123456789");
        ThenTheQueryStringIs("?server=2&refreshToken=123456789");
    }

    [Fact]
    public async Task Should_not_replace_by_empty_scheme()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamScheme(string.Empty)
            .WithServiceName("Ocelot/OcelotApp")
            .WithDownstreamPathTemplate("/api/products/{id}")
            .Build();
        var config = new ServiceProviderConfigurationBuilder()
            .WithType(ServiceFabricServiceDiscoveryProvider.Type)
            .WithHost("localhost")
            .WithPort(19081)
            .Build();
        GivenTheDownStreamRouteIs(new(downstreamRoute));
        GivenTheServiceProviderConfigIs(config);
        GivenTheDownstreamRequestUriIs("https://localhost:19081?PartitionKind=test&PartitionKey=1");
        GivenTheUrlReplacerWillReturnSequence("/api/products/1", "Ocelot/OcelotApp");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("https://localhost:19081/Ocelot/OcelotApp/api/products/1?PartitionKind=test&PartitionKey=1");
    }

    [Fact]
    [Trait("Bug", "952")]
    public async Task Should_map_query_parameters_with_different_names()
    {
        // Arrange
        var methods = new List<string> { "Post", "Get" };
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder()
                .WithOriginalValue("/users?userId={userId}").Build())
            .WithDownstreamPathTemplate("/persons?personId={userId}")
            .WithUpstreamHttpMethod(methods)
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        GivenTheDownStreamRouteIs(new(downstreamRoute, placeholders: [new("{userId}", "webley")])
        { UpstreamHttpMethod = AsHashSet(methods) });
        GivenTheDownstreamRequestUriIs($"http://localhost:5000/users?userId=webley");
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        GivenTheUrlReplacerWillReturn("/persons?personId=webley");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs($"http://localhost:5000/persons?personId=webley");
        ThenTheQueryStringIs($"?personId=webley");
    }

    [Fact]
    [Trait("Bug", "952")]
    public async Task Should_map_query_parameters_with_different_names_and_save_old_param_if_placeholder_and_param_names_differ()
    {
        // Arrange
        var methods = new List<string> { "Post", "Get" };
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder()
                .WithOriginalValue("/users?userId={uid}").Build())
            .WithDownstreamPathTemplate("/persons?personId={uid}")
            .WithUpstreamHttpMethod(methods)
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        GivenTheDownStreamRouteIs(new(downstreamRoute)
        {
            TemplatePlaceholderNameAndValues = [new("{uid}", "webley")],
            UpstreamHttpMethod = AsHashSet(methods),
        });
        GivenTheDownstreamRequestUriIs($"http://localhost:5000/users?userId=webley");
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        GivenTheUrlReplacerWillReturn("/persons?personId=webley");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs($"http://localhost:5000/persons?personId=webley&userId=webley");
        ThenTheQueryStringIs($"?personId=webley&userId=webley");
    }

    [Theory]
    [Trait("Bug", "1174")] // https://github.com/ThreeMammals/Ocelot/issues/1174
    [InlineData("projectNumber=45&startDate=2019-12-12&endDate=2019-12-12", "projectNumber=45&startDate=2019-12-12&endDate=2019-12-12")]
    [InlineData("$filter=ProjectNumber eq 45 and DateOfSale ge 2020-03-01T00:00:00z and DateOfSale le 2020-03-15T00:00:00z", "$filter=ProjectNumber%20eq%2045%20and%20DateOfSale%20ge%202020-03-01T00%3A00%3A00z%20and%20DateOfSale%20le%202020-03-15T00%3A00%3A00z")]
    public async Task Should_forward_query_parameters_without_duplicates(string everythingelse, string query)
    {
        // Arrange
        var methods = new List<string> { "Get" };
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder()
                .WithOriginalValue("/contracts?{everythingelse}").Build())
            .WithDownstreamPathTemplate("/api/contracts?{everythingelse}")
            .WithUpstreamHttpMethod(methods)
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        GivenTheDownStreamRouteIs(new(downstreamRoute)
        {
            TemplatePlaceholderNameAndValues = [new("{everythingelse}", everythingelse)],
            UpstreamHttpMethod = AsHashSet(methods),
        });
        GivenTheDownstreamRequestUriIs($"http://localhost:5000//contracts?{everythingelse}");
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        GivenTheUrlReplacerWillReturn($"/api/contracts?{everythingelse}");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs($"http://localhost:5000/api/contracts?{query}");
        ThenTheQueryStringIs($"?{query}");
    }

    [Theory]
    [Trait("Bug", "748")] // https://github.com/ThreeMammals/Ocelot/issues/748
    [InlineData("/test/{version}/{url}", "/api/{version}/test/{url}", "/test/v1/123", "{url}", "123", "/api/v1/test/123", "")]
    [InlineData("/test/{version}/{url}", "/api/{version}/test/{url}", "/test/v1/123?query=1", "{url}", "123", "/api/v1/test/123?query=1", "?query=1")]
    [InlineData("/test/{version}/{url}", "/api/{version}/test/{url}", "/test/v1/?query=1", "{url}", "", "/api/v1/test/?query=1", "?query=1")]
    [InlineData("/test/{version}/{url}", "/api/{version}/test/{url}", "/test/v1?query=1", "{url}", "", "/api/v1/test?query=1", "?query=1")]
    [InlineData("/test/{version}/{url}", "/api/{version}/test/{url}", "/test/v1/", "{url}", "", "/api/v1/test/", "")]
    [InlineData("/test/{version}/{url}", "/api/{version}/test/{url}", "/test/v1", "{url}", "", "/api/v1/test", "")]
    public async Task Should_fix_issue_748(string upstreamTemplate, string downstreamTemplate, string requestURL, string placeholderName, string placeholderValue, string downstreamURI, string queryString)
    {
        // Arrange
        var methods = new List<string> { "Get" };
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder()
                .WithOriginalValue(upstreamTemplate).Build())
            .WithDownstreamPathTemplate(downstreamTemplate)
            .WithUpstreamHttpMethod(methods)
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        GivenTheDownStreamRouteIs(new(downstreamRoute)
        {
            TemplatePlaceholderNameAndValues = [
                new(placeholderName, placeholderValue),
                new("{version}", "v1"),
            ],
            UpstreamHttpMethod = AsHashSet(methods),
        });
        GivenTheDownstreamRequestUriIs("http://localhost:5000" + requestURL);
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        GivenTheUrlReplacerWillReturn(downstreamURI);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("http://localhost:5000" + downstreamURI);
        ThenTheQueryStringIs(queryString);
    }

    [Fact]
    [Trait("Bug", "748")] // https://github.com/ThreeMammals/Ocelot/issues/748
    public async Task Should_omit_the_ending_slash_from_the_downstream_path_when_the_upstream_path_has_no_ending_slash()
    {
        // Arrange
        var methods = new List<string> { "Get" };
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder()
                .WithOriginalValue("/test/{version}/{url}").Build())
            .WithDownstreamPathTemplate("/api/{version}/test/{url}/") // !!! ending slash
            .WithUpstreamHttpMethod(methods)
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        GivenTheDownStreamRouteIs(new(downstreamRoute)
        {
            TemplatePlaceholderNameAndValues = [
                new("{url}", "abcd"),
                new("{version}", "v1"),
            ],
            UpstreamHttpMethod = AsHashSet(methods),
        });
        GivenTheDownstreamRequestUriIs("http://localhost:5000" + "/test/v1/abcd"); // upstream has no ending slash
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        GivenTheUrlReplacerWillReturn("/api/v1/test/abcd/");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("http://localhost:5000" + "/api/v1/test/abcd");
        ThenTheQueryStringIs("");
    }

    [Fact]
    [Trait("Bug", "2002")]
    public async Task Should_map_when_query_parameters_has_same_names_with_placeholder()
    {
        // Arrange
        const string username = "bbenameur";
        const string groupName = "Paris";
        const string roleid = "123456";
        const string everything = "something=9874565";
        var withGetMethod = new List<string> { "Get" };
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder()
                .WithOriginalValue("/WeatherForecast/{roleid}/groups?username={username}&groupName={groupName}&{everything}")
                .Build())
            .WithDownstreamPathTemplate("/account/{username}/groups/{groupName}/roles?roleId={roleid}&{everything}")
            .WithUpstreamHttpMethod(withGetMethod)
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        GivenTheDownStreamRouteIs(new(downstreamRoute)
        {
            TemplatePlaceholderNameAndValues = [
                new("{username}", username),
                new("{groupName}", groupName),
                new("{roleid}", roleid),
                new("{everything}", everything),
            ],
            UpstreamHttpMethod = AsHashSet(withGetMethod),
        });
        GivenTheDownstreamRequestUriIs($"http://localhost:5000/WeatherForecast/{roleid}/groups?username={username}&groupName={groupName}&{everything}");
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        GivenTheUrlReplacerWillReturn($"/account/{username}/groups/{groupName}/roles?roleId={roleid}&{everything}");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs($"http://localhost:5000/account/{username}/groups/{groupName}/roles?roleId={roleid}&{everything}");
        ThenTheQueryStringIs($"?roleId={roleid}&{everything}");
    }

    [Theory]
    [Trait("Bug", "2116")]
    [InlineData("api/debug()")] // no query
    [InlineData("api/debug%28%29")] // debug()
    public async Task ShouldNotFailToHandleUrlWithSpecialRegexChars(string urlPath)
    {
        // Arrange
        var withGetMethod = new List<string> { "Get" };
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithUpstreamPathTemplate(new UpstreamPathTemplateBuilder()
                .WithOriginalValue("/routed/api/{path}")
                .Build())
            .WithDownstreamPathTemplate("/api/{path}")
            .WithUpstreamHttpMethod(withGetMethod)
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        GivenTheDownStreamRouteIs(new(downstreamRoute)
        {
            TemplatePlaceholderNameAndValues = [
                new("{path}", urlPath),
            ],
            UpstreamHttpMethod = AsHashSet(withGetMethod),
        });
        GivenTheDownstreamRequestUriIs($"http://localhost:5000/{urlPath}");
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        GivenTheUrlReplacerWillReturn($"routed/{urlPath}");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs($"http://localhost:5000/routed/{urlPath}");
        Assert.Equal((int)HttpStatusCode.OK, _httpContext.Response.StatusCode);
    }

    [Theory]
    [Trait("PR", "2351")] // https://github.com/ThreeMammals/Ocelot/pull/2351
    [Trait("Bug", "2346")] // https://github.com/ThreeMammals/Ocelot/issues/2346
    [InlineData("/v1/payment-methods", "{id}",
        "http://localhost:5003/v1/payment-methods?customer_id=12345", null, "?customer_id=12345")]
    [InlineData("/v1/orders", "{id}",
        "http://localhost:5003/v1/orders?orderid=999&customer_id=12345", null, "?orderid=999&customer_id=12345")]
    [InlineData("/v1/users", "{customer_id}",
        "http://localhost:5003/v1/users?id=999", null, "?id=999")]
    [InlineData("/v1/records", "{id1}",
        "http://localhost:5003/v1/records?id1=123&id10=456", "http://localhost:5003/v1/records?id10=456", "?id10=456")]
    public async Task Should_not_corrupt_query_parameter_names_containing_id_when_route_has_id_placeholder(
        string downstreamPath, string placeholder, string url, string downstreamUrl, string query)
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate(downstreamPath)
            .WithUpstreamHttpMethod([HttpMethods.Get])
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        var config = new ServiceProviderConfigurationBuilder()
            .Build();
        GivenTheDownStreamRouteIs(new(
            downstreamRoute,
            placeholders: [new(placeholder, "123")]));
        GivenTheDownstreamRequestUriIs(url);
        GivenTheServiceProviderConfigIs(config);
        GivenTheUrlReplacerWillReturn(downstreamPath);

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs(downstreamUrl ?? url);
        ThenTheQueryStringIs(query);
    }

    private static ReadOnlySpan<char> GetPath(string downstreamPath)
        => DefaultDownstreamPathFormatterTestWrapper.Path(downstreamPath);

    [Theory]
    [InlineData("/api/resource?param=value", "/api/resource")]
    [InlineData("/api/resource?x=1&y=2", "/api/resource")]
    public void GetPath_ShouldReturnSubstringBeforeQuestionMark(string input, string expected)
    {
        // Act
        var result = GetPath(input);

        // Assert
        Assert.Equal(expected, result.ToString());
    }

    [Theory]
    [InlineData("/api/resource", "/api/resource")]
    [InlineData("/api/resource/123", "/api/resource/123")]
    public void GetPath_ShouldReturnFullPath_WhenNoQuestionMark(string input, string expected)
    {
        // Act
        var result = GetPath(input);

        // Assert
        Assert.Equal(expected, result.ToString());
    }

    [Fact]
    public void GetPath_ShouldHandleEmptyString()
    {
        // Act
        var result = GetPath(string.Empty);

        // Assert
        Assert.Equal(string.Empty, result.ToString());
    }

    private static ReadOnlySpan<char> GetQueryString(string downstreamPath)
        => DefaultDownstreamPathFormatterTestWrapper.Query(downstreamPath);

    [Theory]
    [InlineData("/api/resource?param=value", "?param=value")]
    [InlineData("/api/resource?x=1&y=2", "?x=1&y=2")]
    public void GetQueryString_ShouldReturnSubstringStartingWithQuestionMark(string input, string expected)
    {
        // Act
        var result = GetQueryString(input);

        // Assert
        Assert.Equal(expected, result.ToString());
    }

    [Theory]
    [InlineData("/api/resource", "")]
    [InlineData("/api/resource/123", "")]
    public void GetQueryString_ShouldReturnEmpty_WhenNoQuestionMark(string input, string expected)
    {
        // Act
        var result = GetQueryString(input);

        // Assert
        Assert.Equal(expected, result.ToString());
    }

    [Fact]
    public void GetQueryString_ShouldHandleEmptyString()
    {
        // Act
        var result = GetQueryString(string.Empty);

        // Assert
        Assert.Equal(string.Empty, result.ToString());
    }

    [Fact]
    public void GetQueryString_ShouldHandleOnlyQuestionMark()
    {
        // Act
        var result = GetQueryString("?");

        // Assert
        Assert.Equal("?", result.ToString());
    }

    [Theory]
    [InlineData("/service/second", "", "http://localhost:5000/second")]
    [InlineData("/service/second/", "?id=2", "http://localhost:5000/second/?id=2")]
    [InlineData("/namespace.service/third/path", "?id=3", "http://localhost:5000/third/path?id=3")]
    [Trait("Bug", "2428")] // https://github.com/ThreeMammals/Ocelot/issues/2428
    public async Task Should_create_downstream_path_of_dynamic_route_from_upstream_path(string upstreamPath, string query, string expectedUri)
    {
        // Arrange
        var downstreamPath = upstreamPath.TrimStart('/');
        downstreamPath = downstreamPath[downstreamPath.IndexOf('/')..];
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithServiceName("service")
            .WithDownstreamPathTemplate("/first")
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        var route = new Route(true, downstreamRoute)
        {
            DownstreamPathTemplate = new(downstreamPath)
        };
        GivenTheDownStreamRouteIs(route);
        _httpContext.Items.UpsertRoute(route);
        _httpContext.Request.Path = upstreamPath;
        GivenTheDownstreamRequestUriIs("http://localhost:5000" + upstreamPath + query);
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        _replacer.Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<IReadOnlyList<PlaceholderNameAndValue>>()))
            .Returns((string template, IReadOnlyList<PlaceholderNameAndValue> placeholders) => new DownstreamPath(template));

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs(expectedUri);
    }

    [Fact]
    [Trait("PR", "2435")] // https://github.com/ThreeMammals/Ocelot/pull/2435
    public async Task Should_use_downstream_query_when_request_has_no_query()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/products")
            .WithUpstreamHttpMethod(["Get"])
            .WithDownstreamScheme(Uri.UriSchemeHttp)
            .Build();
        GivenTheDownStreamRouteIs(new(downstreamRoute));
        GivenTheDownstreamRequestUriIs("http://localhost:5000/products");
        GivenTheServiceProviderConfigIs(new ServiceProviderConfigurationBuilder().Build());
        GivenTheUrlReplacerWillReturn("/api/products?source=route");

        // Act
        await _middleware.Invoke(_httpContext);

        // Assert
        ThenTheDownstreamRequestUriIs("http://localhost:5000/api/products?source=route");
        ThenTheQueryStringIs("?source=route");
    }

    [Fact]
    [Trait("PR", "2435")] // https://github.com/ThreeMammals/Ocelot/pull/2435
    public void Should_preserve_query_when_no_template_placeholders_match()
    {
        // Arrange
        var request = new DownstreamRequest(new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/products?source=client"));
        var placeholders = new List<PlaceholderNameAndValue> { new("{unused}", "value") };
        // Act
        var result = DefaultDownstreamPathFormatterTestWrapper.RemoveConsumedQuery(request, placeholders);

        // Assert
        result.ShouldBe("?source=client");
    }

    [Fact]
    [Trait("PR", "2435")] // https://github.com/ThreeMammals/Ocelot/pull/2435
    public void Should_remove_query_when_template_placeholder_matches()
    {
        // Arrange
        var request = new DownstreamRequest(new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/products?source=client"));
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new("{source}", "client"),
            new("{unused}", "value"),
        };
        // Act
        var result = DefaultDownstreamPathFormatterTestWrapper.RemoveConsumedQuery(request, placeholders);

        // Assert
        result.ShouldBe(string.Empty);
    }

    private static HashSet<HttpMethod> AsHashSet(IEnumerable<string> collection) => collection.Select(AsHttpMethod).ToHashSet();
    private static HttpMethod AsHttpMethod(string method) => new(method);

    private void GivenTheServiceProviderConfigIs(ServiceProviderConfiguration config)
    {
        var configuration = new InternalConfiguration()
        {
            ServiceProviderConfiguration = config,
        };
        _httpContext.Items.SetIInternalConfiguration(configuration);
    }

    private void GivenTheDownStreamRouteIs(Route route)
    {
        _httpContext.Items.UpsertTemplatePlaceholderNameAndValues(route.TemplatePlaceholderNameAndValues);
        _httpContext.Items.UpsertDownstreamRoute(route.DownstreamRoute[0]);
        _httpContext.Items.UpsertRoute(route);
    }

    private void GivenTheDownstreamRequestUriIs(string uri)
    {
        _request.RequestUri = new Uri(uri);
        _httpContext.Items.UpsertDownstreamRequest(new DownstreamRequest(_request));
    }

    private void GivenTheUrlReplacerWillReturnSequence(params string[] paths)
    {
        var setup = _replacer
            .SetupSequence(x => x.Replace(It.IsAny<string>(), It.IsAny<IReadOnlyList<PlaceholderNameAndValue>>()));
        foreach (var path in paths)
        {
            setup.Returns(new DownstreamPath(path));
        }
    }

    private void GivenTheUrlReplacerWillReturn(string path)
    {
        _downstreamPath = new DownstreamPath(path);
        _replacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<IReadOnlyList<PlaceholderNameAndValue>>()))
            .Returns(_downstreamPath);
    }

    private void ThenTheDownstreamRequestUriIs(string expectedUri)
    {
        _httpContext.Items.DownstreamRequest().ToHttpRequestMessage().RequestUri.OriginalString.ShouldBe(expectedUri);
    }

    private void ThenTheQueryStringIs(string queryString)
    {
        _httpContext.Items.DownstreamRequest().Query.ShouldBe(queryString);
    }
}

