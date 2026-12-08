using Microsoft.AspNetCore.Http;
using Ocelot.Security;

namespace Ocelot.UnitTests.Security;

public sealed class SecurityPolicyExtensionsTests : UnitTest
{
    [Fact]
    public void GetClientIpAddress_should_return_null_for_null_context()
    {
        HttpContext context = null;

        Assert.Null(context.GetClientIpAddress());
    }

    [Fact]
    public void GetClientIpAddress_should_use_first_forwarded_address()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = " 192.168.1.10, 192.168.1.11 ";

        Assert.Equal("192.168.1.10", context.GetClientIpAddress());
    }

    [Fact]
    public void GetClientIpAddress_should_not_use_forwarded_address_when_disabled()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = "192.168.1.10";
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.20");

        Assert.Equal("192.168.1.20", context.GetClientIpAddress(false));
    }

    [Fact]
    public void GetClientIpAddress_should_use_remote_address()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.20");

        Assert.Equal("192.168.1.20", context.GetClientIpAddress());
    }

    [Fact]
    public void GetClientIpAddress_should_use_remote_addr_header()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["REMOTE_ADDR"] = "192.168.1.30";

        Assert.Equal("192.168.1.30", context.GetClientIpAddress());
    }

    [Fact]
    public void GetClientIpAddress_should_normalize_ipv6_loopback()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.IPv6Loopback;

        Assert.Equal("127.0.0.1", context.GetClientIpAddress());
    }

    [Fact]
    public void GetHeaderValue_should_return_empty_for_missing_header()
    {
        var context = new DefaultHttpContext();

        Assert.Equal(string.Empty, context.GetHeaderValue("Missing"));
        Assert.Equal(string.Empty, ((HttpContext)null).GetHeaderValue("Missing"));
    }

    [Fact]
    public void GetHeaderValue_should_return_header_value()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["Test"] = "one,two";

        Assert.Equal("one,two", context.GetHeaderValue("Test"));
    }

    [Fact]
    public void SplitCsv_should_split_and_trim_values()
    {
        Assert.Equal(["one", "two"], "one, two,".SplitCsv());
    }

    [Fact]
    public void SplitCsv_should_return_empty_list_for_blank_input()
    {
        Assert.Empty(" ".SplitCsv());
    }

    [Fact]
    public void SplitCsv_should_return_null_for_blank_input_when_requested()
    {
        Assert.Null(" ".SplitCsv(true));
        Assert.Null(((string)null).SplitCsv(true));
    }
}
