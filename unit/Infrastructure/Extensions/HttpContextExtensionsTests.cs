using Microsoft.AspNetCore.Http;
using Ocelot.Configuration.Builder;
using Ocelot.Infrastructure.Extensions;

namespace Ocelot.UnitTests.Infrastructure.Extensions;

public class HttpContextExtensionsTests
{
    [Fact]
    public void IsOptionsMethod_ShouldReturnTrue_ForOptionsVerb()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethod.Options.Method; // "OPTIONS"

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    public void IsOptionsMethod_ShouldReturnFalse_ForNonOptionsVerbs(string method)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = method;

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsOptionsMethod_ShouldBeCaseInsensitive()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = "options"; // lowercase

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsOptionsMethod_ShouldReturnFalse_WhenMethodIsEmpty()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = string.Empty;

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        Assert.False(result);
    }

    [Theory]
    [Trait("PR", "2446")] // https://github.com/ThreeMammals/Ocelot/pull/2446
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    [Trait("Bug", "GHSA-3jpf-4rxj-6xx5")] // https://github.com/ThreeMammals/Ocelot/security/advisories/GHSA-3jpf-4rxj-6xx5
    [InlineData(null, true)]
    [InlineData("OPTIONS", true)]
    [InlineData("POST", false)]
    public void IsForwardedAsOptions_ShouldDelegateToRequest(string downstreamMethod, bool expected)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Options;
        var route = new DownstreamRouteBuilder()
            .WithDownStreamHttpMethod(downstreamMethod)
            .Build();

        // Act
        var result = context.IsForwardedAsOptions(route);

        // Assert
        Assert.Equal(expected, result);
    }
}
