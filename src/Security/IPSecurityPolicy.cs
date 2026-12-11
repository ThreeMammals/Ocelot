using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Ocelot.Configuration;
using Ocelot.Infrastructure.Extensions;
using Ocelot.Middleware;
using Ocelot.Responses;

namespace Ocelot.Security;

public class IPSecurityPolicy : ISecurityPolicy
{

    public Response Security(DownstreamRoute downstreamRoute, HttpContext context)
    {
        var clientIp = GetClientIpAddress(context);
        var options = downstreamRoute.SecurityOptions;
        if (options == null || clientIp == null)
            return new OkResponse();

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

    public Task<Response> SecurityAsync(DownstreamRoute downstreamRoute, HttpContext context)
        => Task.Run(() => Security(downstreamRoute, context), context.RequestAborted);

    protected virtual IPAddress ClientIpAddress(out string clientIp, HttpContext context = null)
    {
        clientIp = string.Empty;
        // GetClientIpAddress(context);
        return context.Connection?.RemoteIpAddress;
    }

    public static string GetClientIpAddress(HttpContext context, bool tryUseXForwardHeader = true)
    {
        if (context == null)
            return null;

        string ip = null;

        // X-Forwarded-For =>  Using the First entry in the list
        if (string.IsNullOrWhiteSpace(ip) && tryUseXForwardHeader)
        {
            var value = GetHeaderValue(context, "X-Forwarded-For");
            ip = value.SplitCsv().FirstOrDefault();
        }

        // RemoteIpAddress is always null in DNX RC1 Update1 (bug).
        if (string.IsNullOrWhiteSpace(ip) && context.Connection?.RemoteIpAddress != null)
        {
            ip = context.Connection.RemoteIpAddress.ToString();
        }

        if (string.IsNullOrWhiteSpace(ip))
        {
            ip = GetHeaderValue(context, "REMOTE_ADDR");
        }

        if (ip == "::1")
        {
            ip = "127.0.0.1";
        }

        return ip;
    }

    public static string GetHeaderValue(HttpContext httpContext, string headerName)
    {
        if (httpContext?.Request?.Headers?.TryGetValue(headerName, out StringValues values) ?? false)
        {
            return values.ToString();
        }

        return string.Empty;
    }
}
