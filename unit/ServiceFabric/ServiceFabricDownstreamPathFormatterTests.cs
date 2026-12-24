using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.DownstreamUrlCreator;
using Ocelot.Request.Middleware;
using Ocelot.ServiceFabric;
using Ocelot.Values;

namespace Ocelot.UnitTests.ServiceFabric;

public class ServiceFabricDownstreamPathFormatterTests : UnitTest
{
    private readonly Mock<IDownstreamPathPlaceholderReplacer> _replacer = new();
    private readonly ServiceFabricDownstreamPathFormatter _formatter;

    public ServiceFabricDownstreamPathFormatterTests()
    {
        _formatter = new ServiceFabricDownstreamPathFormatter(_replacer.Object);
    }

    [Fact]
    public void Format_should_create_service_fabric_path()
    {
        // Arrange
        const string serviceName = "FabricService_{version}";
        var placeholders = new List<PlaceholderNameAndValue> { new("version", "1") };
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithServiceName(serviceName)
            .Build();
        var configuration = GivenInternalConfiguration("servicefabric");
        var downstreamRequest = new DownstreamRequest();
        _replacer
            .Setup(x => x.Replace(serviceName, placeholders))
            .Returns(new DownstreamPath("FabricService_1"));

        // Act
        _formatter.Format(
            downstreamRequest,
            downstreamRoute,
            configuration,
            placeholders,
            new DownstreamPath("/api/products"));

        // Assert
        downstreamRequest.AbsolutePath.ShouldBe("/FabricService_1/api/products");
        _replacer.Verify(x => x.Replace(serviceName, placeholders), Times.Once);
    }

    [Fact]
    public void Format_should_use_default_behavior_when_provider_type_is_not_service_fabric()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithServiceName("FabricService")
            .Build();
        var downstreamRequest = new DownstreamRequest();

        // Act
        _formatter.Format(
            downstreamRequest,
            downstreamRoute,
            GivenInternalConfiguration("Consul"),
            Array.Empty<PlaceholderNameAndValue>(),
            new DownstreamPath("/api/products?source=route"));

        // Assert
        downstreamRequest.AbsolutePath.ShouldBe("/api/products");
        downstreamRequest.Query.ShouldBe("?source=route");
        _replacer.VerifyNoOtherCalls();
    }

    [Fact]
    public void Format_should_use_default_behavior_when_route_does_not_use_service_discovery()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithServiceName(string.Empty)
            .Build();
        var downstreamRequest = new DownstreamRequest();

        // Act
        _formatter.Format(
            downstreamRequest,
            downstreamRoute,
            GivenInternalConfiguration(ServiceFabricServiceDiscoveryProvider.Type),
            Array.Empty<PlaceholderNameAndValue>(),
            new DownstreamPath("/api/products?source=route"));

        // Assert
        downstreamRequest.AbsolutePath.ShouldBe("/api/products");
        downstreamRequest.Query.ShouldBe("?source=route");
        _replacer.VerifyNoOtherCalls();
    }

    [Fact]
    public void Format_should_apply_default_query_processing_before_service_fabric_prefix()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithServiceName("App/Service")
            .Build();
        var downstreamRequest = new DownstreamRequest(new HttpRequestMessage(
            HttpMethod.Get,
            "http://localhost/users?userId=42&source=client"));
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new("{userId}", "42"),
        };
        _replacer
            .Setup(x => x.Replace("App/Service", placeholders))
            .Returns(new DownstreamPath("App/Service"));

        // Act
        _formatter.Format(
            downstreamRequest,
            downstreamRoute,
            GivenInternalConfiguration(ServiceFabricServiceDiscoveryProvider.Type),
            placeholders,
            new DownstreamPath("/persons?personId=42"));

        // Assert
        downstreamRequest.AbsolutePath.ShouldBe("/App/Service/persons");
        downstreamRequest.Query.ShouldBe("?personId=42&source=client");
    }

    [Fact]
    public void Format_should_remove_query_placeholder_mapped_to_service_fabric_path()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithServiceName("App/Service")
            .Build();
        var downstreamRequest = new DownstreamRequest(new HttpRequestMessage(
            HttpMethod.Get,
            "http://localhost/products?productId=42&source=client"));
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new("{productId}", "42"),
        };
        _replacer
            .Setup(x => x.Replace("App/Service", placeholders))
            .Returns(new DownstreamPath("App/Service"));

        // Act
        _formatter.Format(
            downstreamRequest,
            downstreamRoute,
            GivenInternalConfiguration(ServiceFabricServiceDiscoveryProvider.Type),
            placeholders,
            new DownstreamPath("/products/42"));

        // Assert
        downstreamRequest.AbsolutePath.ShouldBe("/App/Service/products/42");
        downstreamRequest.Query.ShouldBe("?source=client");
    }

    private static InternalConfiguration GivenInternalConfiguration(string providerType) => new()
    {
        ServiceProviderConfiguration = new ServiceProviderConfigurationBuilder()
            .WithType(providerType)
            .Build(),
    };
}
