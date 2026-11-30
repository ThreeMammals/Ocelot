using Ocelot.Configuration.File;

namespace Ocelot.UnitTests.Configuration.FileModels;

public class FileDynamicRoutingOptionsTests
{
    [Fact]
    public void Properties_CanBeConfigured()
    {
        var urlPath = new FileDynamicRoutingUrlPathOptions
        {
            Delimiter = ':',
            IsHeaderManagement = true,
            Segments = 2,
        };
        var options = new FileDynamicRoutingOptions
        {
            Router = nameof(Ocelot.ServiceDiscovery.MultipleSegmentUrlPathDynamicRouter),
            UrlPath = urlPath,
        };

        Assert.Equal("MultipleSegmentUrlPathDynamicRouter", options.Router);
        Assert.Same(urlPath, options.UrlPath);
        Assert.Equal(':', options.UrlPath.Delimiter);
        Assert.True(options.UrlPath.IsHeaderManagement);
        Assert.Equal(2, options.UrlPath.Segments);
    }
}
