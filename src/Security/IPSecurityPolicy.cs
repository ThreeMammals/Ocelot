using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Infrastructure.Extensions;
using Ocelot.Responses;

namespace Ocelot.Security;

public class IPSecurityPolicy : ISecurityPolicy
{
    private readonly IHttpContextAccessor _contextAccessor;
    public IPSecurityPolicy(IHttpContextAccessor contextAccessor)
    {
        ArgumentNullException.ThrowIfNull(contextAccessor);
        _contextAccessor = contextAccessor;
    }

    public Response Security(DownstreamRoute route, HttpContext context)
    {
        var ip = ClientIpAddress(out string clientIp, context);
        if (ip is not null)
            clientIp = ip.ToString(); // Prefer IPAddress over the detected string

        var options = route.SecurityOptions;
        if (options == null)
            return new OkResponse();

        if (clientIp.IsEmpty() && (options.IPAllowedList.Count > 0 || options.IPBlockedList.Count > 0))
        {
            var error = new SecurityError("Access denied: client IP could not be determined.");
            return new ErrorResponse(error);
        }

        if (options.IPBlockedList.Count > 0 && options.IPBlockedList.Contains(clientIp))
        {
            var error = new SecurityError($"Access denied: client IP {clientIp} is blocked.");
            return new ErrorResponse(error);
        }

        if (options.IPAllowedList.Count > 0 && !options.IPAllowedList.Contains(clientIp))
        {
            var error = new SecurityError($"Access denied: client IP {clientIp} is not in the allow list.");
            return new ErrorResponse(error);
        }

        return new OkResponse();
    }

    public async Task<Response> SecurityAsync(DownstreamRoute route, HttpContext context)
    {
        var cancellationToken = context.RequestAborted;
        var securityTask = Task.Run(() => Security(route, context), cancellationToken);
        return await securityTask.WaitAsync(cancellationToken);
    }

    protected virtual IPAddress ClientIpAddress(out string clientIp, HttpContext context = null)
    {
        clientIp = GetClientIpAddress(context);
        return context.Connection?.RemoteIpAddress;
    }

    // TODO: Add support of Forwarded header -> https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Forwarded
    protected virtual string GetClientIpAddress(HttpContext context,
        bool useRemoteIpAddress = true, bool useXForwardedFor = false, bool useCustomHeaders = false, bool useLoopback = true)
    {
        context ??= _contextAccessor.HttpContext;
        if (context == null)
            return null;

        var ip = useRemoteIpAddress
            ? RemoteIpAddress(context)
            : string.Empty;

        if (ip.IsEmpty() && useXForwardedFor)
            ip = XForwardedFor(context);

        if (ip.IsEmpty() && useCustomHeaders)
            ip = CustomHeaders(context);

        if (useLoopback)
            ip = Loopback(ip);

        return ip;
    }

    // https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/X-Forwarded-For
    protected virtual string XForwardedFor(HttpContext context = null)
    {
        context ??= _contextAccessor.HttpContext;
        var ip = string.Empty;
        if (context.Request.Headers.TryGetValue("X-Forwarded-For", out var xff) && xff.Count > 0)
        {
            ip = xff.ToString().SplitCsv().FirstOrDefault(); // client IP is in 1st position due to header syntax -> <client>, <proxy>, …, <proxyN>
        }
        return ip;
    }

    protected virtual string RemoteIpAddress(HttpContext context = null)
    {
        context ??= _contextAccessor.HttpContext;
        return context.Connection?.RemoteIpAddress != null
            ? context.Connection.RemoteIpAddress.ToString()
            : string.Empty;
    }

    protected virtual string CustomHeaders(HttpContext context = null)
    {
        context ??= _contextAccessor.HttpContext;
        return context.Request.Headers.TryGetValue("REMOTE_ADDR", out var addr)
            ? addr.ToString()
            : string.Empty;
    }

    protected virtual string Loopback(string detectedIp, HttpContext context = null)
    {
        context ??= _contextAccessor.HttpContext;
        return detectedIp == "::1" || IPAddress.TryParse(detectedIp, out var address) && address == IPAddress.IPv6Loopback
            ? IPAddress.Loopback.ToString()
            : detectedIp;
    }
}
