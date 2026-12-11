using Microsoft.AspNetCore.Http;
using Ocelot.Infrastructure.Extensions;
using Ocelot.Security;

namespace Ocelot.UnitTests.Security;

public sealed class SecurityPolicyExtensionsTests : UnitTest
{
    [Fact]
    public void GetClientIpAddress_should_return_null_for_null_context()
    {
        // Arrange
        HttpContext context = null;

        // Act, Assert
        Assert.Null(IPSecurityPolicy.GetClientIpAddress(context));
    }

    [Fact]
    public void GetClientIpAddress_should_use_first_forwarded_address()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = " 192.168.1.10, 192.168.1.11 ";

        // Act, Assert
        Assert.Equal("192.168.1.10", IPSecurityPolicy.GetClientIpAddress(context));
    }

    [Fact]
    public void GetClientIpAddress_should_not_use_forwarded_address_when_disabled()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = "192.168.1.10";
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.20");

        // Act, Assert
        Assert.Equal("192.168.1.20", IPSecurityPolicy.GetClientIpAddress(context, false));
    }

    [Fact]
    public void GetClientIpAddress_should_use_remote_address()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.20");

        // Act, Assert
        Assert.Equal("192.168.1.20", IPSecurityPolicy.GetClientIpAddress(context));
    }

    [Fact]
    public void GetClientIpAddress_should_use_remote_addr_header()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["REMOTE_ADDR"] = "192.168.1.30";

        // Act, Assert
        Assert.Equal("192.168.1.30", IPSecurityPolicy.GetClientIpAddress(context));
    }

    [Fact]
    public void GetClientIpAddress_should_normalize_ipv6_loopback()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.IPv6Loopback;

        // Act, Assert
        Assert.Equal("127.0.0.1", IPSecurityPolicy.GetClientIpAddress(context));
    }

    [Fact]
    public void GetHeaderValue_should_return_empty_for_missing_header()
    {
        // Arrange
        var context = new DefaultHttpContext();

        // Act, Assert
        Assert.Equal(string.Empty, IPSecurityPolicy.GetHeaderValue(context, "Missing"));
        // Act, Assert
        Assert.Equal(string.Empty, IPSecurityPolicy.GetHeaderValue(((HttpContext)null), "Missing"));
    }

    [Fact]
    public void GetHeaderValue_should_return_header_value()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["Test"] = "one,two";

        // Act, Assert
        Assert.Equal("one,two", IPSecurityPolicy.GetHeaderValue(context, "Test"));
    }

    [Fact]
    public void SplitCsv_should_split_and_trim_values()
    {
        // Arrange, Act
        var actual = "one, two,".SplitCsv();

        // Assert
        Assert.Equal(["one", "two"], actual);
    }

    [Fact]
    public void SplitCsv_should_return_empty_list_for_blank_input()
    {
        // Arrange, Act
        var actual = " ".SplitCsv();

        // Assert
        Assert.Empty(actual);
    }

    [Fact]
    public void SplitCsv_should_return_null_for_blank_input_when_requested()
    {
        // Arrange
        // Act
        var actual = " ".SplitCsv(true);
        var actualNull = ((string)null).SplitCsv(true);

        // Assert
        Assert.Null(actual);
        Assert.Null(actualNull);
    }
}
