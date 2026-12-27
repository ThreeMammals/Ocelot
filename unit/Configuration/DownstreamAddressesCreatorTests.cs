using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Logging;

namespace Ocelot.UnitTests.Configuration;

public class DownstreamAddressesCreatorTests : UnitTest
{
    public readonly DownstreamAddressesCreator _creator;
    private readonly DownstreamAddressesCreator _loggingCreator;
    private readonly List<string> _warnings = new();
    private readonly List<string> _debugs = new();

    public DownstreamAddressesCreatorTests()
    {
        _creator = new DownstreamAddressesCreator();

        var logger = new Mock<IOcelotLogger>();
        logger.Setup(x => x.LogWarning(It.IsAny<Func<string>>()))
            .Callback<Func<string>>(f => _warnings.Add(f.Invoke()));
        logger.Setup(x => x.LogDebug(It.IsAny<Func<string>>()))
            .Callback<Func<string>>(f => _debugs.Add(f.Invoke()));
        var factory = new Mock<IOcelotLoggerFactory>();
        factory.Setup(x => x.CreateLogger<DownstreamAddressesCreator>()).Returns(logger.Object);
        _loggingCreator = new DownstreamAddressesCreator(factory.Object);
    }

    [Fact]
    public void Should_do_nothing()
    {
        // Arrange
        var route = new FileRoute();
        var expected = new List<DownstreamHostAndPort>();

        // Act
        var result = _creator.Create(route);

        // Assert
        result.TheThenFollowingIsReturned(expected);
    }

    [Fact]
    public void Should_create_downstream_addresses_from_old_downstream_path_and_port()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new("test", 80),
            },
        };
        var expected = new List<DownstreamHostAndPort>
        {
            new("test", 80),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.TheThenFollowingIsReturned(expected);
    }

    [Fact]
    public void Should_create_downstream_addresses_from_downstream_host_and_ports()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new("test", 80),
                new("west", 443),
            },
        };
        var expected = new List<DownstreamHostAndPort>
        {
            new("test", 80),
            new("west", 443),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.TheThenFollowingIsReturned(expected);
    }

    #region Feat 692: Downstream host aliases

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("{ServiceA}", "ServiceA")]
    [InlineData("{service-a.v2_x}", "service-a.v2_x")]
    [InlineData("{}", "")]
    [InlineData("{ }", " ")]
    public void TryGetAlias_WholeHostInBraces_ShouldBeAlias(string host, string expected)
    {
        // Arrange, Act
        var isAlias = DownstreamAddressesCreator.TryGetAlias(host, out var alias);

        // Assert
        Assert.True(isAlias);
        Assert.Equal(expected, alias);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("localhost")]
    [InlineData("{ServiceA}.internal")]
    [InlineData("api.{ServiceA}")]
    [InlineData("{ServiceA}{ServiceB}")]
    [InlineData("{{ServiceA}}")]
    [InlineData("{ServiceA")]
    [InlineData("ServiceA}")]
    [InlineData(" {ServiceA}")]
    [InlineData("{ServiceA} ")]
    [InlineData("{")]
    [InlineData("}")]
    public void TryGetAlias_NotWholeHostInBraces_ShouldNotBeAlias(string host)
    {
        // Arrange, Act
        var isAlias = DownstreamAddressesCreator.TryGetAlias(host, out var alias);

        // Assert
        Assert.False(isAlias);
        Assert.Null(alias);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("ServiceA")]
    [InlineData("servicea")]
    [InlineData("SERVICEA")]
    public void TryFindHost_DefinedAlias_ShouldFindIgnoringCase(string alias)
    {
        // Arrange
        var global = GivenGlobalConfiguration();

        // Act
        var found = DownstreamAddressesCreator.TryFindHost(alias, global, out var host);

        // Assert
        Assert.True(found);
        Assert.Equal("localhost", host.Host);
        Assert.Equal(5005, host.Port);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("ServiceX")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void TryFindHost_UndefinedAlias_ShouldNotFind(string alias)
    {
        // Arrange
        var global = GivenGlobalConfiguration();

        // Act
        var found = DownstreamAddressesCreator.TryFindHost(alias, global, out var host);

        // Assert
        Assert.False(found);
        Assert.Null(host);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void TryFindHost_NoGlobalConfigurationOrNoHosts_ShouldNotFind()
    {
        // Arrange
        var noHosts = new FileGlobalConfiguration { DownstreamHosts = null };

        // Act, Assert
        Assert.False(DownstreamAddressesCreator.TryFindHost("ServiceA", null, out _));
        Assert.False(DownstreamAddressesCreator.TryFindHost("ServiceA", noHosts, out _));
        Assert.False(DownstreamAddressesCreator.TryFindHost("ServiceA", new(), out _));
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_NoAliases_ShouldCreateTheSameAsWithoutGlobalConfiguration()
    {
        // Arrange
        var route = GivenRoute(new("test", 80), new("west", 443));
        var global = GivenGlobalConfiguration();

        // Act
        var result = _loggingCreator.Create(route, global);

        // Assert
        result.TheThenFollowingIsReturned(_creator.Create(route));
        Assert.Empty(_warnings);
        Assert.Empty(_debugs);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("{ServiceA}", 0, "localhost", 5005)] // host and port come from the alias
    [InlineData("{servicea}", 0, "localhost", 5005)] // alias names are matched ignoring case
    [InlineData("{ServiceA}", 8081, "localhost", 8081)] // the port of the route wins
    [InlineData("{ServiceB}", 0, "service-b.internal", 0)] // no port in the route and in the alias
    [InlineData("{ServiceB}", 443, "service-b.internal", 443)]
    public void Create_DefinedAlias_ShouldResolveHostAndPort(string host, int port, string expectedHost, int expectedPort)
    {
        // Arrange
        var route = GivenRoute(new FileHostAndPort(host, port));
        var global = GivenGlobalConfiguration();

        // Act
        var result = _loggingCreator.Create(route, global);

        // Assert
        result.TheThenFollowingIsReturned(new() { new(expectedHost, expectedPort) });
        Assert.Empty(_warnings);
        var message = Assert.Single(_debugs);
        Assert.Equal($"Route '/test': downstream host alias '{host}' resolved to '{expectedHost}:{expectedPort}'.", message);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_AliasesMixedWithHosts_ShouldResolveEachEntryKeepingOrder()
    {
        // Arrange
        var route = GivenRoute(new("{ServiceA}", 0), new("literal", 80), new("{ServiceB}", 0), new("{ServiceA}", 0));
        var global = GivenGlobalConfiguration();

        // Act
        var result = _loggingCreator.Create(route, global);

        // Assert
        result.TheThenFollowingIsReturned(new()
        {
            new("localhost", 5005),
            new("literal", 80),
            new("service-b.internal", 0),
            new("localhost", 5005),
        });
        Assert.Equal(3, _debugs.Count);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_DefinedAlias_ShouldNotChangeFileModels()
    {
        // Arrange
        var route = GivenRoute(new FileHostAndPort("{ServiceA}", 0));
        var global = GivenGlobalConfiguration();

        // Act
        _ = _loggingCreator.Create(route, global);

        // Assert
        var host = Assert.Single(route.DownstreamHostAndPorts);
        Assert.Equal("{ServiceA}", host.Host);
        Assert.Equal(0, host.Port);
        Assert.Equal(2, global.DownstreamHosts.Count);
        Assert.Equal("localhost", global.DownstreamHosts["ServiceA"].Host);
        Assert.Equal(5005, global.DownstreamHosts["ServiceA"].Port);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("{ServiceX}")] // typo in the alias name
    [InlineData("{}")] // empty alias name
    [InlineData("{Broken}")] // has no definition
    public void Create_AliasCannotBeResolved_ShouldKeepHostAsWrittenAndLogWarning(string host)
    {
        // Arrange
        var route = GivenRoute(new FileHostAndPort(host, 80));
        var global = GivenGlobalConfiguration();
        global.DownstreamHosts.Add("Broken", null);

        // Act
        var result = _loggingCreator.Create(route, global);

        // Assert
        result.TheThenFollowingIsReturned(new() { new(host, 80) });
        Assert.Empty(_debugs);
        var message = Assert.Single(_warnings);
        Assert.Equal($"Route '/test': downstream host alias '{host}' is not defined in GlobalConfiguration.DownstreamHosts, so the host is used as written.", message);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("{ServiceA}.internal")]
    [InlineData("{ServiceA}{ServiceB}")]
    [InlineData("{ServiceA")]
    [InlineData(" {ServiceA}")]
    public void Create_HostWithBracesIsNotAlias_ShouldKeepHostAsWrittenAndLogWarning(string host)
    {
        // Arrange
        var route = GivenRoute(new FileHostAndPort(host, 80));
        var global = GivenGlobalConfiguration();

        // Act
        var result = _loggingCreator.Create(route, global);

        // Assert
        result.TheThenFollowingIsReturned(new() { new(host, 80) });
        Assert.Empty(_debugs);
        var message = Assert.Single(_warnings);
        Assert.Equal($"Route '/test': downstream host '{host}' contains braces but is not an alias reference, so it is used as written. An alias must be the whole Host value, for example '{{ServiceA}}'.", message);
    }

    [Theory]
    [Trait("Feat", "692")]
    [InlineData("{ServiceX}")]
    [InlineData("{ServiceA}.internal")]
    public void Create_ServiceDiscoveryRoute_ShouldNotLogWarnings(string host)
    {
        // Arrange: hosts of the route are not used when service discovery is on
        var route = GivenRoute(new FileHostAndPort(host, 80));
        route.ServiceName = "my-service";
        var global = GivenGlobalConfiguration();

        // Act
        var result = _loggingCreator.Create(route, global);

        // Assert
        result.TheThenFollowingIsReturned(new() { new(host, 80) });
        Assert.Empty(_warnings);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_NoGlobalConfigurationOrNoHosts_ShouldKeepHostsAsWritten()
    {
        // Arrange
        var route = GivenRoute(new("{ServiceA}", 80), new("literal", 81));
        var noHosts = new FileGlobalConfiguration { DownstreamHosts = null };
        var expected = new List<DownstreamHostAndPort> { new("{ServiceA}", 80), new("literal", 81) };

        // Act, Assert
        _loggingCreator.Create(route, null).TheThenFollowingIsReturned(expected);
        _loggingCreator.Create(route, noHosts).TheThenFollowingIsReturned(expected);
        _loggingCreator.Create(route, new()).TheThenFollowingIsReturned(expected);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_NoHost_ShouldKeepHostAsWrittenAndNotLog()
    {
        // Arrange: a host is required by validation, so the creator only passes the entry through
        var route = GivenRoute(new FileHostAndPort(null, 80));
        var global = GivenGlobalConfiguration();

        // Act
        var result = _loggingCreator.Create(route, global);

        // Assert
        result.TheThenFollowingIsReturned(new() { new(null, 80) });
        Assert.Empty(_warnings);
        Assert.Empty(_debugs);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_CreatedWithoutLoggerFactory_ShouldResolveAndNotLog()
    {
        // Arrange
        var route = GivenRoute(new("{ServiceA}", 0), new("{ServiceX}", 80), new("{ServiceA}.internal", 81));
        var global = GivenGlobalConfiguration();

        // Act
        var result = _creator.Create(route, global);

        // Assert
        result.TheThenFollowingIsReturned(new()
        {
            new("localhost", 5005),
            new("{ServiceX}", 80),
            new("{ServiceA}.internal", 81),
        });
    }

    [Fact]
    [Trait("Feat", "692")]
    public void Create_CustomImplementationWithoutNewOverload_ShouldFallBackToTheOldOverload()
    {
        // Arrange: a custom creator written before the new overload was introduced
        IDownstreamAddressesCreator custom = new CustomCreator();
        var route = GivenRoute(new FileHostAndPort("{ServiceA}", 0));

        // Act
        var result = custom.Create(route, GivenGlobalConfiguration());

        // Assert
        result.TheThenFollowingIsReturned(new() { new("custom", 1) });
    }

    private sealed class CustomCreator : IDownstreamAddressesCreator
    {
        public List<DownstreamHostAndPort> Create(FileRoute route) => new() { new("custom", 1) };
    }

    private static FileRoute GivenRoute(params FileHostAndPort[] hosts) => new()
    {
        UpstreamPathTemplate = "/test",
        DownstreamHostAndPorts = hosts.ToList(),
    };

    private static FileGlobalConfiguration GivenGlobalConfiguration()
    {
        var global = new FileGlobalConfiguration();
        global.DownstreamHosts.Add("ServiceA", new("localhost", 5005));
        global.DownstreamHosts.Add("ServiceB", new("service-b.internal", 0));
        return global;
    }
    #endregion
}

internal static class ListOfDownstreamHostAndPortExtensions
{
    public static void TheThenFollowingIsReturned(this List<DownstreamHostAndPort> actual, List<DownstreamHostAndPort> expecteds)
    {
        actual.Count.ShouldBe(expecteds.Count);

        for (var i = 0; i < actual.Count; i++)
        {
            var result = actual[i];
            var expected = expecteds[i];

            result.Host.ShouldBe(expected.Host);
            result.Port.ShouldBe(expected.Port);
        }
    }
}
