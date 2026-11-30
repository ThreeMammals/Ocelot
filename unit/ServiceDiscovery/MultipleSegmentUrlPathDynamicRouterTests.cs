using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Ocelot.Configuration.File;
using Ocelot.ServiceDiscovery;
using System.Reflection;

namespace Ocelot.UnitTests.ServiceDiscovery;

[Trait("PR", "1198")] // https://github.com/ThreeMammals/Ocelot/pull/1198
[Trait("Feat", "1188")] // https://github.com/ThreeMammals/Ocelot/issues/1188
public class MultipleSegmentUrlPathDynamicRouterTests : UnitTest
{
    private MultipleSegmentUrlPathDynamicRouter _routing;
    private readonly Mock<IHttpContextAccessor> contextAccessor = new();
    private readonly IConfiguration _configuration;

    public MultipleSegmentUrlPathDynamicRouterTests()
    {
        contextAccessor.Setup(x => x.HttpContext).Returns(new DefaultHttpContext());
        _configuration = new ConfigurationBuilder().Build();
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration);
    }

    [Fact]
    public void Delimiter_NoOptions()
    {
        // Arrange, Act
        char actual = (char)Delimiter().GetValue(_routing);

        Assert.Equal(MultipleSegmentUrlPathDynamicRouter.DefaultDelimiter, actual);
    }

    [Fact]
    public void Segments_IsZeroByDefault()
    {
        var actual = Segments().GetValue(_routing);

        Assert.Equal(MultipleSegmentUrlPathDynamicRouter.DefaultSegments, actual);
    }

    [Fact]
    public void Delimiter_WithOptions()
    {
        // Arrange, Act
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, null);
        char actual = (char)Delimiter().GetValue(_routing);
        Assert.Equal(MultipleSegmentUrlPathDynamicRouter.DefaultDelimiter, actual);

        // Arrange, Act
        var options = Options.Create((MultipleSegmentUrlPathDynamicRouterOptions)null);
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        actual = (char)Delimiter().GetValue(_routing);
        Assert.Equal(MultipleSegmentUrlPathDynamicRouter.DefaultDelimiter, actual);

        // Arrange, Act
        options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions('*'));
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        actual = (char)Delimiter().GetValue(_routing);
        Assert.Equal('*', actual);
    }

    [Fact]
    public void Segments_WithOptions()
    {
        // Arrange, Act
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, null);
        int actual = (int)Segments().GetValue(_routing);
        Assert.Equal(MultipleSegmentUrlPathDynamicRouter.DefaultSegments, actual);

        // Arrange, Act
        var options = Options.Create((MultipleSegmentUrlPathDynamicRouterOptions)null);
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        actual = (int)Segments().GetValue(_routing);
        Assert.Equal(MultipleSegmentUrlPathDynamicRouter.DefaultSegments, actual);

        // Arrange, Act
        options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions(123));
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        actual = (int)Segments().GetValue(_routing);
        Assert.Equal(123, actual);
    }

    [Fact]
    public void IsHeaderManagement_WithOptions()
    {
        // Arrange, Act
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, null);
        bool actual = (bool)IsHeaderManagement().GetValue(_routing);
        Assert.False(actual);

        // Arrange, Act
        var options = Options.Create((MultipleSegmentUrlPathDynamicRouterOptions)null);
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        actual = (bool)IsHeaderManagement().GetValue(_routing);
        Assert.False(actual);

        // Arrange, Act
        options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions(true));
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        actual = (bool)IsHeaderManagement().GetValue(_routing);
        Assert.True(actual);
    }

    [Fact]
    public void JsonOptions_OverrideConfiguredOptions()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["GlobalConfiguration:MultipleSegmentUrlPathDynamicRouter:Delimiter"] = "#",
                ["GlobalConfiguration:MultipleSegmentUrlPathDynamicRouter:Segments"] = "2",
                ["GlobalConfiguration:MultipleSegmentUrlPathDynamicRouter:IsHeaderManagement"] = "true",
            })
            .Build();
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            Delimiter = ':',
            Segments = 1,
            IsHeaderManagement = false,
        });
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, configuration, options);

        Assert.Equal('#', (char)Delimiter().GetValue(_routing));
        Assert.Equal(2, Segments().GetValue(_routing));
        Assert.True((bool)IsHeaderManagement().GetValue(_routing));
    }

    [Fact]
    public void GlobalConfigurationOptions_OverrideConfiguredOptions()
    {
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            Delimiter = ':',
            Segments = 1,
            IsHeaderManagement = false,
        });
        var globalOptions = Monitor(new FileGlobalConfiguration
        {
            DynamicRouting = new()
            {
                UrlPath = new()
                {
                    Delimiter = '#',
                    Segments = 2,
                    IsHeaderManagement = true,
                },
            },
        });

        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, null, options, globalOptions);

        Assert.Equal('#', (char)Delimiter().GetValue(_routing));
        Assert.Equal(2, Segments().GetValue(_routing));
        Assert.True((bool)IsHeaderManagement().GetValue(_routing));
    }

    [Fact]
    public void NullGlobalConfigurationOptions_UseConfiguredOptions()
    {
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            Delimiter = ':',
            Segments = 2,
            IsHeaderManagement = true,
        });
        var globalOptions = Monitor(null);

        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, null, options, globalOptions);

        Assert.Equal(':', (char)Delimiter().GetValue(_routing));
        Assert.Equal(2, Segments().GetValue(_routing));
        Assert.True((bool)IsHeaderManagement().GetValue(_routing));
    }

    [Fact]
    public void MissingGlobalUrlPathOptions_UseConfiguredOptions()
    {
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            Delimiter = ':',
            Segments = 2,
            IsHeaderManagement = true,
        });
        var globalOptions = Monitor(new FileGlobalConfiguration
        {
            DynamicRouting = new(),
        });

        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, null, options, globalOptions);

        Assert.Equal(':', (char)Delimiter().GetValue(_routing));
        Assert.Equal(2, Segments().GetValue(_routing));
        Assert.True((bool)IsHeaderManagement().GetValue(_routing));
    }

    [Fact]
    public void JsonOptions_OverrideGlobalConfigurationOptions()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["GlobalConfiguration:MultipleSegmentUrlPathDynamicRouter:Delimiter"] = "#",
                ["GlobalConfiguration:MultipleSegmentUrlPathDynamicRouter:Segments"] = "2",
                ["GlobalConfiguration:MultipleSegmentUrlPathDynamicRouter:IsHeaderManagement"] = "true",
            })
            .Build();
        var globalOptions = Monitor(new FileGlobalConfiguration
        {
            DynamicRouting = new()
            {
                UrlPath = new()
                {
                    Delimiter = ':',
                    Segments = 1,
                    IsHeaderManagement = false,
                },
            },
        });

        _routing = new MultipleSegmentUrlPathDynamicRouter(
            contextAccessor.Object, configuration, globalOptions: globalOptions);

        Assert.Equal('#', (char)Delimiter().GetValue(_routing));
        Assert.Equal(2, Segments().GetValue(_routing));
        Assert.True((bool)IsHeaderManagement().GetValue(_routing));
    }

    [Fact]
    public void GlobalConfigurationOptions_AreReadFromMonitorCurrentValue()
    {
        var current = new FileGlobalConfiguration
        {
            DynamicRouting = new()
            {
                UrlPath = new() { Delimiter = ':' },
            },
        };
        var globalOptions = new Mock<IOptionsMonitor<FileGlobalConfiguration>>();
        globalOptions.Setup(x => x.CurrentValue).Returns(() => current);
        _routing = new MultipleSegmentUrlPathDynamicRouter(
            contextAccessor.Object, null, globalOptions: globalOptions.Object);

        Assert.Equal(':', (char)Delimiter().GetValue(_routing));

        current = new FileGlobalConfiguration
        {
            DynamicRouting = new()
            {
                UrlPath = new() { Delimiter = '@' },
            },
        };

        Assert.Equal('@', (char)Delimiter().GetValue(_routing));
    }

    [Fact]
    public void Options_WithoutConfiguration_UseConfiguredOptions()
    {
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            Delimiter = ':',
            Segments = 2,
            IsHeaderManagement = true,
        });
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, null, options);

        Assert.Equal(':', (char)Delimiter().GetValue(_routing));
        Assert.Equal(2, Segments().GetValue(_routing));
        Assert.True((bool)IsHeaderManagement().GetValue(_routing));
    }

    [Fact]
    public void JsonOptions_OverrideConfiguredOptionsWithDefaultValues()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["GlobalConfiguration:MultipleSegmentUrlPathDynamicRouter:Delimiter"] = "$",
                ["GlobalConfiguration:MultipleSegmentUrlPathDynamicRouter:Segments"] = "0",
                ["GlobalConfiguration:MultipleSegmentUrlPathDynamicRouter:IsHeaderManagement"] = "false",
            })
            .Build();
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            Delimiter = ':',
            Segments = 1,
            IsHeaderManagement = true,
        });
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, configuration, options);

        Assert.Equal(MultipleSegmentUrlPathDynamicRouter.DefaultDelimiter, (char)Delimiter().GetValue(_routing));
        Assert.Equal(MultipleSegmentUrlPathDynamicRouter.DefaultSegments, Segments().GetValue(_routing));
        Assert.False((bool)IsHeaderManagement().GetValue(_routing));
    }

    [Fact]
    public void PartialJsonOptions_FallBackToConfiguredOptions()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["GlobalConfiguration:MultipleSegmentUrlPathDynamicRouter:Segments"] = "2",
            })
            .Build();
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            Delimiter = ':',
            Segments = 1,
            IsHeaderManagement = true,
        });
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, configuration, options);

        Assert.Equal(':', (char)Delimiter().GetValue(_routing));
        Assert.Equal(2, Segments().GetValue(_routing));
        Assert.True((bool)IsHeaderManagement().GetValue(_routing));
    }

    private PropertyInfo Delimiter() => _routing.GetType().GetProperty(nameof(Delimiter), BindingFlags.NonPublic | BindingFlags.Instance);
    private PropertyInfo Segments() => _routing.GetType().GetProperty(nameof(Segments), BindingFlags.NonPublic | BindingFlags.Instance);
    private PropertyInfo IsHeaderManagement() => _routing.GetType().GetProperty(nameof(IsHeaderManagement), BindingFlags.NonPublic | BindingFlags.Instance);

    private static IOptionsMonitor<FileGlobalConfiguration> Monitor(FileGlobalConfiguration value)
    {
        var monitor = new Mock<IOptionsMonitor<FileGlobalConfiguration>>();
        monitor.Setup(x => x.CurrentValue).Returns(value);
        return monitor.Object;
    }

    [Theory]
    [InlineData("/authorization$path", "authorization", "/path")]
    [InlineData("/authorization$/path", "authorization", "/path")]
    [InlineData("/authorization/$/path", "authorization", "/path")]
    [InlineData("/authorization/api/user$/path", "authorization/api/user", "/path")]
    [InlineData("/authorization/api/user$path", "authorization/api/user", "/path")]
    [InlineData("/authorization/api/user/$/path", "authorization/api/user", "/path")]
    [InlineData("/authorization/api/user$", "authorization/api/user", "/")]
    [InlineData("/namespace.authorization/api$/path", "authorization/api", "/path", "namespace")]
    [InlineData("/namespace.authorization$path", "authorization", "/path", "namespace")]
    public void GetServiceName_UsesDelimiterToSplitServiceNameAndDownstreamPath(
        string upstreamPath, string expectedServiceName, string expectedDownstreamPath, string expectedNamespace = "")
    {
        // Arrange
        contextAccessor.Object.HttpContext.Request.Path = upstreamPath;

        // Act
        var actualServiceName = _routing.GetServiceName(upstreamPath);
        var actualDownstreamPath = _routing.GetDownstreamPath();

        // Assert
        Assert.Equal(expectedServiceName, actualServiceName.Name);
        Assert.Equal(expectedNamespace, actualServiceName.Namespace);
        Assert.Equal(expectedDownstreamPath, actualDownstreamPath);
    }

    [Fact]
    public void GetServiceName_UsesBaseRoutingWithoutDelimiter()
    {
        // Arrange
        contextAccessor.Object.HttpContext.Request.Path = "/authorization/api";

        // Act
        var actualServiceName = _routing.GetServiceName();
        var actualDownstreamPath = _routing.GetDownstreamPath();

        // Assert
        Assert.Equal("authorization", actualServiceName.Name);
        Assert.Equal("/api", actualDownstreamPath);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/")]
    public void GetServiceName_WithEmptyPathUsesRootPath(string urlPath)
    {
        // Arrange
        var routing = new TestableMultipleSegmentsRouting(contextAccessor.Object, _configuration);

        // Act
        var actualServiceName = routing.GetServiceName(urlPath);
        var actualDownstreamPath = routing.GetDownstreamPathForTest(urlPath);

        // Assert
        Assert.Equal(string.Empty, actualServiceName.Name);
        Assert.Equal(string.Empty, actualServiceName.Namespace);
        Assert.Equal("/", actualDownstreamPath);
    }

    [Fact]
    public void GetServiceName_UsesConfiguredDelimiterWhenDelimiterIsNotOverridden()
    {
        // Arrange
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions { Delimiter = '#' });
        var routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);

        // Act
        var actualServiceName = routing.GetServiceName("/authorization/api#path");

        // Assert
        Assert.Equal("authorization/api", actualServiceName.Name);
    }

    [Fact]
    public void GetServiceName_ReplacesSlashCustomDelimiterWithDefault()
    {
        // Arrange
        var routing = new SlashDelimiterRouting(contextAccessor.Object, _configuration);

        // Act
        var actual = routing.GetServiceName("/authorization/api$path");

        // Assert
        Assert.Equal("authorization/api", actual.Name);
    }

    [Fact]
    public void GetServiceName_UsesDefaultDelimiterWithoutOptions()
    {
        // Arrange, Act
        var actual = _routing.GetServiceName("/authorization/api$path");

        // Assert
        Assert.Equal("authorization/api", actual.Name);
    }

    [Fact]
    public void GetServiceName_UsesOverriddenDelimiterInsteadOfConfiguredDelimiter()
    {
        // Arrange
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions('$'));
        var routing = new HashDelimiterRouting(contextAccessor.Object, _configuration, options);

        // Act, Assert
        var actual = routing.GetServiceName("/authorization/api#path"); // overridden delimiter is #
        Assert.Equal("authorization/api", actual.Name);

        // Act, Assert
        actual = routing.GetServiceName("/authorization/api$path"); // options delimiter is $ for base class
        Assert.Equal("authorization", actual.Name);
    }

    [Theory]
    [InlineData("/authorization/api/user%23", "authorization/api/user", "/")]
    [InlineData("/authorization/api/user%23path", "authorization/api/user", "/path")]
    [InlineData("/namespace.authorization/api%23/path", "authorization/api", "/path", "namespace")]
    [InlineData("/namespace.authorization/api%23/path#section", "authorization/api", "/path#section", "namespace")]
    public void GetServiceName_UsesEncodedHashDelimiter_PathDecoded(
        string upstreamPath, string serviceName, string downstreamPath, string @namespace = "")
    {
        // Arrange
        contextAccessor.Object.HttpContext.Request.Path = upstreamPath;
        _routing = new HashDelimiterRouting(contextAccessor.Object, _configuration);

        // Act
        var actual = _routing.GetServiceName(upstreamPath);
        var actualPath = _routing.GetDownstreamPath();

        // Assert
        Assert.Equal(serviceName, actual.Name);
        Assert.Equal(@namespace, actual.Namespace);
        Assert.Equal(downstreamPath, actualPath);
    }

    [Theory]
    [InlineData(true, "%23extra", "/ns.service/api%23/path", "service/api", "ns", "/path")]
    [InlineData(true, "@ignored", "/service/api@path", "service/api", "", "/path")]
    [InlineData(true, "%40%23", "/service/api@path", "service/api", "", "/path")]
    [InlineData(true, "", "/service/api:part", "service/api", "", "/part")]
    [InlineData(true, "%2F", "/service/api:part", "service/api", "", "/part")]
    [InlineData(false, "%23", "/service/api:part", "service/api", "", "/part")]
    public void DelimiterHeader_OverridesConfigurationOnlyWhenEnabled(
        bool isHeaderManagement, string header, string path, string name, string serviceNamespace, string downstream)
    {
        // Arrange
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions(':', isHeaderManagement));
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        contextAccessor.Object.HttpContext.Request.Headers[MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Delimiter] = header;
        contextAccessor.Object.HttpContext.Request.Path = path;

        // Act
        var service = _routing.GetServiceName(path);
        var downstreamPath = _routing.GetDownstreamPath();

        // Assert
        Assert.Equal(name, service.Name);
        Assert.Equal(serviceNamespace, service.Namespace);
        Assert.Equal(downstream, downstreamPath);
    }

    [Theory]
    [InlineData("1", "/ns.service/api:part", "service", "ns", "/api:part")]
    [InlineData("2", "/ns.service/api/path", "service/api", "ns", "/path")]
    [InlineData("2", "/service/api/", "service/api", "", "/")]
    [InlineData("3", "/service/api/path", "service", "", "/api/path")] // fallback
    [InlineData("2147483647", "/service/api/path", "service", "", "/api/path")] // fallback
    [InlineData("0", "/service/api:path", "service/api", "", "/path")]
    [InlineData("-1", "/service/api:path", "service/api", "", "/path")]
    [InlineData("invalid", "/service/api:path", "service/api", "", "/path")]
    [InlineData("2147483648", "/service/api:path", "service/api", "", "/path")]
    [InlineData("0", "/service/api$path", "service", "", "/api$path")] // fallback to 1st segment
    [InlineData("0", "/service/api#path", "service", "", "/api#path")] // fallback to 1st segment
    public void SegmentHeader_SelectsBoundaryOrFallsBack(
        string segments, string path, string name, string serviceNamespace, string downstream)
    {
        // Arrange
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration,
            Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions('#', true)));
        var request = contextAccessor.Object.HttpContext.Request;
        request.Path = path;
        request.Headers[MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Segments] = segments;
        request.Headers[MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Delimiter] = ":";

        // Act
        var service = _routing.GetServiceName(path);
        var downstreamPath = _routing.GetDownstreamPath();

        // Assert
        Assert.Equal(name, service.Name);
        Assert.Equal(serviceNamespace, service.Namespace);
        Assert.Equal(downstream, downstreamPath);
    }

    [Theory]
    [InlineData(1, "/service/api/path", "service", "/api/path")]
    [InlineData(2, "/service/api/path", "service/api", "/path")]
    [InlineData(3, "/service/api:part", "service", "/api:part")]
    [InlineData(0, "/service/api:part", "service/api", "/part")]
    [InlineData(-1, "/service/api:part", "service/api", "/part")]
    public void SegmentsOption_SelectsModeOnlyWhenPositive(
        int segments, string path, string name, string downstream)
    {
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            Delimiter = ':',
            Segments = segments,
        });
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        contextAccessor.Object.HttpContext.Request.Path = path;

        var service = _routing.GetServiceName();
        var downstreamPath = _routing.GetDownstreamPath();

        Assert.Equal(name, service.Name);
        Assert.Equal(downstream, downstreamPath);
    }

    [Fact]
    public void SegmentsOption_IgnoresDelimiterHeaderInSegmentsMode()
    {
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            Delimiter = ':',
            IsHeaderManagement = true,
            Segments = 2,
        });
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        var request = contextAccessor.Object.HttpContext.Request;
        request.Headers[MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Delimiter] = "#";
        request.Path = "/service/api/path#downstream";

        var service = _routing.GetServiceName();
        var downstreamPath = _routing.GetDownstreamPath();

        Assert.Equal("service/api", service.Name);
        Assert.Equal("/path#downstream", downstreamPath);
    }

    [Fact]
    public void OverriddenSegments_TakesPrecedenceOverConfiguredSegments()
    {
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions(3)
        {
            IsHeaderManagement = true,
        });
        _routing = new TwoSegmentsRouting(contextAccessor.Object, _configuration, options);

        var service = _routing.GetServiceName("/service/api/path");
        Assert.Equal("service/api", service.Name);
    }

    [Fact]
    public void SegmentHeader_TakesPrecedenceOverOverriddenSegments()
    {
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions(3)
        {
            IsHeaderManagement = true,
        });
        _routing = new TwoSegmentsRouting(contextAccessor.Object, _configuration, options);
        contextAccessor.Object.HttpContext.Request.Headers[
            MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Segments] = "1";

        var service = _routing.GetServiceName("/service/api/path");
        Assert.Equal("service", service.Name);
    }

    [Theory]
    [InlineData("2", "service/api", "/path/downstream")]
    [InlineData("-1", "service/api/path", "/downstream")]
    [InlineData("invalid", "service/api/path", "/downstream")]
    [InlineData("2147483648", "service/api/path", "/downstream")]
    [InlineData(null, "service/api/path", "/downstream")]
    public void SegmentHeader_OverridesOrFallsBackToConfiguredSegments(
        string header, string name, string downstream)
    {
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            IsHeaderManagement = true,
            Segments = 3,
        });
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        var request = contextAccessor.Object.HttpContext.Request;
        if (header != null)
            request.Headers[MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Segments] = header;
        request.Path = "/service/api/path/downstream";

        var service = _routing.GetServiceName();
        var downstreamPath = _routing.GetDownstreamPath();

        Assert.Equal(name, service.Name);
        Assert.Equal(downstream, downstreamPath);
    }

    [Fact]
    public void ZeroSegmentHeader_SwitchesConfiguredSegmentsModeToDelimiterMode()
    {
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions
        {
            Delimiter = ':',
            IsHeaderManagement = true,
            Segments = 2,
        });
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration, options);
        var request = contextAccessor.Object.HttpContext.Request;
        request.Headers[MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Segments] = "0";
        request.Path = "/service/api:downstream";

        var service = _routing.GetServiceName();
        var downstreamPath = _routing.GetDownstreamPath();

        Assert.Equal("service/api", service.Name);
        Assert.Equal("/downstream", downstreamPath);
    }

    [Fact]
    public void DisabledHeaderManagement_IgnoresBothHeadersWithoutAccessingHttpContext()
    {
        // Arrange
        contextAccessor.Setup(x => x.HttpContext).Returns((HttpContext)null);
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration,
            Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions(false)));

        // Act
        var service = _routing.GetServiceName("/service/api$path");

        // Assert
        Assert.Equal("service/api", service.Name);
    }

    [Fact]
    public void DisabledHeaderManagement_IgnoresBothHeaders()
    {
        // Arrange
        var request = contextAccessor.Object.HttpContext.Request;
        request.Path = "/service/api:details";
        request.Headers[MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Delimiter] = "@";
        request.Headers[MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Segments] = "1";
        _routing = new MultipleSegmentUrlPathDynamicRouter(contextAccessor.Object, _configuration,
            Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions(':')));

        // Act
        var service = _routing.GetServiceName();
        var downstreamPath = _routing.GetDownstreamPath();

        // Assert
        Assert.Equal("service/api", service.Name);
        Assert.Equal("/details", downstreamPath);
    }

    [Fact]
    public void EnabledHeader_OverridesVirtualDelimiter()
    {
        // Arrange
        var options = Options.Create(new MultipleSegmentUrlPathDynamicRouterOptions(true));
        _routing = new HashDelimiterRouting(contextAccessor.Object, _configuration, options);
        contextAccessor.Object.HttpContext.Request.Headers[MultipleSegmentUrlPathDynamicRouter.Headers.Ocelot_DynamicRouting_UrlPath_Delimiter] = ":";

        // Act
        var service = _routing.GetServiceName("/service/api:path");

        // Assert
        Assert.Equal("service/api", service.Name);
    }

    private sealed class HashDelimiterRouting(
        IHttpContextAccessor contextAccessor, IConfiguration configuration,
        IOptions<MultipleSegmentUrlPathDynamicRouterOptions> options = null)
        : MultipleSegmentUrlPathDynamicRouter(contextAccessor, configuration, options)
    {
        protected override char Delimiter => '#';
    }

    private sealed class SlashDelimiterRouting(IHttpContextAccessor contextAccessor, IConfiguration configuration)
        : MultipleSegmentUrlPathDynamicRouter(contextAccessor, configuration)
    {
        protected override char Delimiter => Slash;
    }

    private sealed class TwoSegmentsRouting(
        IHttpContextAccessor contextAccessor, IConfiguration configuration, IOptions<MultipleSegmentUrlPathDynamicRouterOptions> options)
        : MultipleSegmentUrlPathDynamicRouter(contextAccessor, configuration, options)
    {
        protected override int Segments => 2;
    }

    private sealed class TestableMultipleSegmentsRouting(IHttpContextAccessor contextAccessor, IConfiguration configuration)
        : MultipleSegmentUrlPathDynamicRouter(contextAccessor, configuration)
    {
        public string GetDownstreamPathForTest(string upstreamUrlPath)
            => GetDownstreamPath(upstreamUrlPath);
    }
}
