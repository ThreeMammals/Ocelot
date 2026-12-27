using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Ocelot.Configuration.File;
using System.Text;

namespace Ocelot.UnitTests.Configuration.FileModels;

public class FileGlobalConfigurationTests : UnitTest
{
    private const string Json = """
        {
          "GlobalConfiguration": {
            "DownstreamHosts": {
              "ServiceA": { "Host": "localhost", "Port": 5005 },
              "ServiceB": { "Host": "service-b.internal" }
            }
          }
        }
        """;

    [Fact]
    [Trait("Feat", "692")]
    public void Ctor_DownstreamHosts_ShouldBeEmptyByDefault()
    {
        // Arrange, Act
        FileGlobalConfiguration actual = new();

        // Assert
        Assert.NotNull(actual.DownstreamHosts);
        Assert.Empty(actual.DownstreamHosts);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void DownstreamHosts_BoundFromConfiguration_ShouldContainAliases()
    {
        // Arrange
        var configuration = GivenConfiguration(Json);

        // Act
        var actual = configuration.Get<FileConfiguration>().GlobalConfiguration.DownstreamHosts;

        // Assert
        Assert.Equal(2, actual.Count);
        Assert.Equal("localhost", actual["ServiceA"].Host);
        Assert.Equal(5005, actual["ServiceA"].Port);
        Assert.Equal("service-b.internal", actual["ServiceB"].Host);
        Assert.Equal(0, actual["ServiceB"].Port);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void DownstreamHosts_HostOverriddenByUpperCaseKey_ShouldOverrideHostAndKeepPort()
    {
        // Arrange: the override mimics an environment variable such as GLOBALCONFIGURATION__DOWNSTREAMHOSTS__SERVICEA__HOST
        var overrides = new Dictionary<string, string>
        {
            ["GLOBALCONFIGURATION:DOWNSTREAMHOSTS:SERVICEA:HOST"] = "service-a.production",
        };
        var configuration = GivenConfiguration(Json, overrides);

        // Act
        var actual = configuration.Get<FileConfiguration>().GlobalConfiguration.DownstreamHosts;

        // Assert: the casing of the bound alias name is not guaranteed, so it is found ignoring case
        Assert.Equal(2, actual.Count);
        var serviceA = actual.Single(x => x.Key.Equals("ServiceA", StringComparison.OrdinalIgnoreCase)).Value;
        Assert.Equal("service-a.production", serviceA.Host);
        Assert.Equal(5005, serviceA.Port);
    }

    [Fact]
    [Trait("Feat", "692")]
    public void DownstreamHosts_NewtonsoftRoundTrip_ShouldKeepAliases()
    {
        // Arrange
        var expected = new FileConfiguration();
        expected.GlobalConfiguration.DownstreamHosts.Add("ServiceA", new("localhost", 5005));

        // Act
        var json = JsonConvert.SerializeObject(expected);
        var actual = JsonConvert.DeserializeObject<FileConfiguration>(json);

        // Assert
        var alias = Assert.Single(actual.GlobalConfiguration.DownstreamHosts);
        Assert.Equal("ServiceA", alias.Key);
        Assert.Equal("localhost", alias.Value.Host);
        Assert.Equal(5005, alias.Value.Port);
    }

    private static IConfigurationRoot GivenConfiguration(string json, Dictionary<string, string> overrides = null)
    {
        var builder = new ConfigurationBuilder()
            .AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(json)));
        if (overrides != null)
        {
            builder.AddInMemoryCollection(overrides);
        }

        return builder.Build();
    }
}
