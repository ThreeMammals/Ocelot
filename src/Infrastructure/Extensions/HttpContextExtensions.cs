using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;

namespace Ocelot.Infrastructure.Extensions;

public static class HttpContextExtensions
{
    public static bool IsOptionsMethod(this HttpContext context)
        => context.Request.IsOptionsMethod();

    /// <inheritdoc cref="HttpRequestExtensions.IsForwardedAsOptions(HttpRequest, DownstreamRoute)"/>
    public static bool IsForwardedAsOptions(this HttpContext context, DownstreamRoute route)
        => context.Request.IsForwardedAsOptions(route);
}
