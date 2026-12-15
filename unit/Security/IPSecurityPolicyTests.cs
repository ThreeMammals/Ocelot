using Microsoft.AspNetCore.Http;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.Responses;
using Ocelot.Security;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;

namespace Ocelot.UnitTests.Security;

public sealed class IPSecurityPolicyTests : UnitTest
{
    private readonly DownstreamRouteBuilder _downstreamRouteBuilder = new();
    private readonly IPSecurityPolicy _policy;
    private readonly DefaultHttpContext _context = new();
    private readonly SecurityOptionsCreator _securityOptionsCreator = new();
    private static readonly FileGlobalConfiguration Empty = new();
    private readonly Mock<IHttpContextAccessor> _contextAccessor = new();

    public IPSecurityPolicyTests()
    {
        _context.Items.UpsertDownstreamRequest(new DownstreamRequest(new HttpRequestMessage(HttpMethod.Get, "http://test.com")));
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.1")[0];
        _policy = new(_contextAccessor.Object);
    }

    [Fact]
    public void Should_return_OkResponse_when_options_null()
    {
        // Arrange
        _downstreamRouteBuilder.WithSecurityOptions(null);
        _context.Items.UpsertDownstreamRoute(_downstreamRouteBuilder.Build());

        var actual = _policy.Security(_context.Items.DownstreamRoute(), _context);

        // Assert
        Assert.False(actual.IsError);
        Assert.IsType<OkResponse>(actual);
    }

    [Fact]
    public void Should_return_OkResponse_when_RemoteIpAddress_null()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = null;
        var options = new FileSecurityOptions();

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
        Assert.IsType<OkResponse>(actual);
    }

    [Theory]
    [InlineData("192.168.1.1", "")]
    [InlineData("", "192.168.1.1")]
    public void Should_deny_when_IP_security_is_configured_but_remote_IP_is_unknown(string allowed, string blocked)
    {
        // Arrange
        _context.Connection.RemoteIpAddress = null;
        var options = new FileSecurityOptions(allowed, blocked);

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
        Assert.IsType<ErrorResponse>(actual);
    }

    [Fact]
    public void Should_No_blocked_Ip_and_allowed_Ip()
    {
        // Arrange, Act
        var actual = WhenTheSecurityPolicy(new());

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_blockedIp_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.1")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.1");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_blockedIp_clientIp_Not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.2")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.1");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_allowedIp_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.1")[0];
        var options = new FileSecurityOptions("192.168.1.1");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_allowedIp_clientIp_Not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.2")[0];
        var options = new FileSecurityOptions("192.168.1.1");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_cidrNotation_allowed24_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.10.5")[0];
        var options = new FileSecurityOptions("192.168.1.0/24");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_cidrNotation_allowed24_clientIp_not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.5")[0];
        var options = new FileSecurityOptions("192.168.1.0/24");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_cidrNotation_allowed29_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.10")[0];
        var options = new FileSecurityOptions("192.168.1.0/29");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_cidrNotation_blocked24_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.1")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.0/24");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_cidrNotation_blocked24_clientIp_not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.10.1")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.0/24");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_range_allowed_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.15")[0];
        var options = new FileSecurityOptions("192.168.1.0-192.168.1.10");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_range_allowed_clientIp_not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.8")[0];
        var options = new FileSecurityOptions("192.168.1.0-192.168.1.10");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_range_blocked_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.5")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.0-192.168.1.10");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_range_blocked_clientIp_not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.15")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.0-192.168.1.10");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_shortRange_allowed_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.15")[0];
        var options = new FileSecurityOptions("192.168.1.0-10");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_shortRange_allowed_clientIp_not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.8")[0];
        var options = new FileSecurityOptions("192.168.1.0-10");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_shortRange_blocked_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.5")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.0-10");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_shortRange_blocked_clientIp_not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.15")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.0-10");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_ipSubnet_allowed_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.10.15")[0];
        var options = new FileSecurityOptions("192.168.1.0/255.255.255.0");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_ipSubnet_allowed_clientIp_not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.15")[0];
        var options = new FileSecurityOptions("192.168.1.0/255.255.255.0");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_ipSubnet_blocked_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.15")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.0/255.255.255.0");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_ipSubnet_blocked_clientIp_not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.10.1")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.0/255.255.255.0");

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_exludeAllowedFromBlocked_moreAllowed_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.150")[0];
        var options = new FileSecurityOptions("192.168.0.0/255.255.0.0", "192.168.1.100-200", false);

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_exludeAllowedFromBlocked_moreAllowed_clientIp_not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.150")[0];
        var options = new FileSecurityOptions("192.168.0.0/255.255.0.0", "192.168.1.100-200", true);

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public void Should_exludeAllowedFromBlocked_moreBlocked_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.10")[0];
        var options = new FileSecurityOptions("192.168.1.10-20", "192.168.1.0/23", false);

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public void Should_exludeAllowedFromBlocked_moreBlocked_clientIp_not_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.10")[0];
        var options = new FileSecurityOptions("192.168.1.10-20", "192.168.1.0/23", true);

        // Act
        var actual = WhenTheSecurityPolicy(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    [Trait("Feat", "2170")]
    public void Should_route_config_overrides_global_config()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.10")[0];
        var globalConfig = new FileGlobalConfiguration
        {
            SecurityOptions = new FileSecurityOptions("192.168.1.30-50", "192.168.1.1-100", true),
        };
        var localConfig = new FileSecurityOptions("192.168.1.10", "", false);

        // Act
        var actual = WhenTheSecurityPolicy(localConfig, globalConfig);

        // Assert
        Assert.False(actual.IsError);
    }

    private void SetupContext(FileSecurityOptions options, FileGlobalConfiguration global = null)
    {
        var securityOptions = _securityOptionsCreator.Create(options, global ?? Empty);
        _downstreamRouteBuilder.WithSecurityOptions(securityOptions);
        _context.Items.UpsertDownstreamRoute(_downstreamRouteBuilder.Build());
    }

    private Response WhenTheSecurityPolicy(FileSecurityOptions options, FileGlobalConfiguration global = null)
    {
        SetupContext(options, global);
        return _policy.Security(_context.Items.DownstreamRoute(), _context);
    }
    private Task<Response> WhenTheSecurityPolicyAsync(FileSecurityOptions options, FileGlobalConfiguration global = null)
    {
        SetupContext(options, global);
        return _policy.SecurityAsync(_context.Items.DownstreamRoute(), _context);
    }

    #region PR 2392
    [Fact]
    public async Task Should_SecurityAsync_No_blocked_Ip_and_allowed_Ip()
    {
        // Arrange
        var options = new FileSecurityOptions();

        // Act
        var actual = await WhenTheSecurityPolicyAsync(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public async Task Should_SecurityAsync_blockedIp_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.1")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.1");

        // Act
        var actual = await WhenTheSecurityPolicyAsync(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public async Task Should_SecurityAsync_allowedIp_clientIp_allow()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.1")[0];
        var options = new FileSecurityOptions("192.168.1.1");

        // Act
        var actual = await WhenTheSecurityPolicyAsync(options);

        // Assert
        Assert.False(actual.IsError);
    }

    [Fact]
    public async Task Should_SecurityAsync_allowedIp_clientIp_block()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.2")[0];
        var options = new FileSecurityOptions("192.168.1.1");

        // Act
        var actual = await WhenTheSecurityPolicyAsync(options);

        // Assert
        Assert.True(actual.IsError);
    }

    [Fact]
    public async Task Should_SecurityAsync_respect_request_cancellation_token()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        _context.RequestAborted = cts.Token;
        var options = new FileSecurityOptions();
        
        // Create a mock context that introduces delay when accessing RemoteIpAddress
        // This ensures the Task.Run has time to be cancelled before the sync method completes
        const int RemoteIpAddressTimeoutMilliseconds = 100; // 100ms delay
        var mockConnection = new MockConnectionInfo(_context.Connection.RemoteIpAddress, RemoteIpAddressTimeoutMilliseconds);
        var contextWithDelay = new DefaultHttpContext()
        {
            RequestAborted = cts.Token
        };
        contextWithDelay.Features.Set<ConnectionInfo>(mockConnection);
        contextWithDelay.Items.UpsertDownstreamRequest(_context.Items.DownstreamRequest());
        
        var securityOptions = _securityOptionsCreator.Create(options, Empty);
        _downstreamRouteBuilder.WithSecurityOptions(securityOptions);
        contextWithDelay.Items.UpsertDownstreamRoute(_downstreamRouteBuilder.Build());

        // Act
        var securityAsync = _policy.SecurityAsync(contextWithDelay.Items.DownstreamRoute(), contextWithDelay);
        cts.Cancel();

        // Assert - Should handle cancellation gracefully and throw TaskCanceledException
        var ex = await Record.ExceptionAsync(() => securityAsync);
        Assert.NotNull(ex);
        Assert.IsType<TaskCanceledException>(ex);
    }

    [Fact]
    public async Task Should_SecurityAsync_returns_ok_response_when_security_passes()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.1")[0];
        var options = new FileSecurityOptions();

        // Act
        var actual = await WhenTheSecurityPolicyAsync(options);

        // Assert
        Assert.IsType<OkResponse>(actual);
        Assert.False(actual.IsError);
    }

    [Fact]
    public async Task Should_SecurityAsync_returns_error_response_when_blocked()
    {
        // Arrange
        _context.Connection.RemoteIpAddress = Dns.GetHostAddresses("192.168.1.1")[0];
        var options = new FileSecurityOptions(blockedIPs: "192.168.1.1");

        // Act
        var actual = await WhenTheSecurityPolicyAsync(options);

        // Assert
        Assert.IsType<ErrorResponse>(actual);
        Assert.True(actual.IsError);
    }
    #endregion

    #region PR 1221 -> https://github.com/ThreeMammals/Ocelot/pull/1221
    private MethodInfo GetClientIpAddress() => _policy.GetType().GetMethod(nameof(GetClientIpAddress), BindingFlags.NonPublic | BindingFlags.Instance);
    private string GetClientIpAddress(HttpContext context,
        bool useRemoteIpAddress = true, bool useXForwardedFor = false, bool useCustomHeaders = false, bool useLoopback = true)
        => (string)GetClientIpAddress().Invoke(_policy, [context, useRemoteIpAddress, useXForwardedFor, useCustomHeaders, useLoopback]);

    private MethodInfo GetProtectedMethod(string methodName)
        => _policy.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);

    private T InvokeProtected<T>(string methodName, params object[] arguments)
        => (T)GetProtectedMethod(methodName).Invoke(_policy, arguments);

    [Fact]
    public void GetClientIpAddress_should_return_null_for_null_context()
    {
        // Arrange
        HttpContext context = null;

        // Act
        var ip = GetClientIpAddress(context);

        // Assert
        Assert.Null(ip);
    }

    [Fact]
    public void GetClientIpAddress_should_use_first_forwarded_address()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = " 192.168.1.10, 192.168.1.11 ";

        // Act
        var ip = GetClientIpAddress(context, useRemoteIpAddress: false, useXForwardedFor: true);
        // Assert
        Assert.Equal("192.168.1.10", ip);
    }

    [Fact]
    public void GetClientIpAddress_should_not_use_forwarded_address_when_disabled()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = "192.168.1.10";
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.20");

        // Act
        var ip = GetClientIpAddress(context, useXForwardedFor: false);

        // Assert
        Assert.Equal("192.168.1.20", ip);
    }

    [Fact]
    public void GetClientIpAddress_should_use_remote_address()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.20");
        context.Request.Headers["X-Forwarded-For"] = "192.168.1.10";

        // Act
        var ip = GetClientIpAddress(context, useXForwardedFor: true);

        // Assert
        Assert.Equal("192.168.1.20", ip);
    }

    [Fact]
    public void GetClientIpAddress_should_ignore_untrusted_headers_by_default()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = "192.168.1.10";
        context.Request.Headers["REMOTE_ADDR"] = "192.168.1.30";

        // Act
        var ip = GetClientIpAddress(context);

        // Assert
        Assert.Empty(ip);
    }

    [Fact]
    public void GetClientIpAddress_should_use_remote_addr_header()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["REMOTE_ADDR"] = "192.168.1.30";

        // Act
        var ip = GetClientIpAddress(context, useCustomHeaders: true);

        // Assert
        Assert.Equal("192.168.1.30", ip);
    }

    [Fact]
    public void GetClientIpAddress_should_normalize_ipv6_loopback()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.IPv6Loopback;

        // Act
        var ip = GetClientIpAddress(context, useLoopback: true);

        // Assert
        Assert.Equal("127.0.0.1", ip);
    }

    [Fact]
    public void GetClientIpAddress_should_not_normalize_loopback_when_disabled()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.IPv6Loopback;

        // Act
        var ip = GetClientIpAddress(context, useLoopback: false);

        // Assert
        Assert.Equal("::1", ip);
    }

    [Fact]
    public void ClientIpAddress_should_handle_missing_connection()
    {
        // Arrange
        var request = new Mock<HttpRequest>();
        request.SetupGet(x => x.Headers).Returns(new HeaderDictionary
        {
            ["REMOTE_ADDR"] = "192.168.1.30",
        });
        var context = new Mock<HttpContext>();
        context.SetupGet(x => x.Request).Returns(request.Object);
        context.SetupGet(x => x.Connection).Returns((ConnectionInfo)null);
        object[] arguments = [null, context.Object];

        // Act
        var ip = ClientIpAddress(arguments);

        // Assert
        Assert.Null(ip);
        Assert.Empty((string)arguments[0]);
    }
    private IPAddress ClientIpAddress(params object[] arguments)
        => (IPAddress)GetProtectedMethod(nameof(ClientIpAddress)).Invoke(_policy, arguments);

    [Fact]
    public void Client_ip_helpers_should_use_accessor_context()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = "192.168.1.10";
        context.Request.Headers["REMOTE_ADDR"] = "192.168.1.30";
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.20");
        _contextAccessor.SetupGet(x => x.HttpContext).Returns(context);

        // Act
        var forwardedIp = InvokeProtected<string>("XForwardedFor", [null]);
        var remoteIp = InvokeProtected<string>("RemoteIpAddress", [null]);
        var customIp = InvokeProtected<string>("CustomHeaders", [null]);
        var loopbackArguments = new object[] { "192.168.1.40", null };
        var normalizedLoopbackArguments = new object[] { "::1", context };
        var loopback = (string)GetProtectedMethod("Loopback").Invoke(_policy, loopbackArguments);
        var normalizedLoopback = (string)GetProtectedMethod("Loopback").Invoke(_policy, normalizedLoopbackArguments);

        // Assert
        Assert.Equal("192.168.1.10", forwardedIp);
        Assert.Equal("192.168.1.20", remoteIp);
        Assert.Equal("192.168.1.30", customIp);
        Assert.Equal("192.168.1.40", loopback);
        Assert.Equal("127.0.0.1", normalizedLoopback);
    }

    [Fact]
    public void GetHeaderValue_should_return_empty_for_missing_header()
    {
        // Arrange
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-Missing"] = "192.168.1.10";

        // Act
        var ip = GetClientIpAddress(context, useXForwardedFor: true);

        // Assert
        Assert.Equal(string.Empty, ip);
    }
    #endregion
}

/// <summary>
/// Mock connection that introduces a 100ms delay when accessing RemoteIpAddress.
/// This gives the cancellation token time to trigger before the synchronous Security() method completes.
/// </summary>
internal class MockConnectionInfo(IPAddress ipAddress, int remoteIpAddressTimeout) : ConnectionInfo
{
    private readonly IPAddress _ipAddress = ipAddress;
    private readonly int _remoteIpAddressTimeout = remoteIpAddressTimeout;

    public override IPAddress RemoteIpAddress
    {
        get
        {
            Thread.Sleep(_remoteIpAddressTimeout);
            return _ipAddress;
        }
        set { }
    }

    public override string Id { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    public override int RemotePort { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    public override IPAddress LocalIpAddress { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    public override int LocalPort { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    public override X509Certificate2 ClientCertificate { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public override Task<X509Certificate2> GetClientCertificateAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
