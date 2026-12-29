using Ocelot.Configuration.File;

namespace Ocelot.UnitTests.Authentication;

public class FileAuthenticationOptionsTests
{
    [Fact]
    public void ToString_Serialized()
    {
        // Arrange
        FileAuthenticationOptions opts = new()
        {
            AllowAnonymous = true,
            AllowedScopes = ["2"],
            AuthenticationProviderKey = "3",
            AuthenticationProviderKeys = ["4", "5"],
            BearerErrorDescription = "invalid",
            BearerRealm = "api",
            BearerResourceMetadata = "https://api.ocelot.net/.well-known/oauth-protected-resource",
            HideCredentials = true,
            RequireHttps = true,
        };

        // Act
        var actual = opts.ToString();

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(actual));
        Assert.Equal("AllowAnonymous:True,AllowedScopes:['2'],AuthenticationProviderKey:'3',AuthenticationProviderKeys:['4','5'],BearerErrorDescription:'invalid',BearerRealm:'api',BearerResourceMetadata:'https://api.ocelot.net/.well-known/oauth-protected-resource',HideCredentials:True,RequireHttps:True", actual);
    }
}
