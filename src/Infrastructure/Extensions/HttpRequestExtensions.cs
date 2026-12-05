using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;

namespace Ocelot.Infrastructure.Extensions;

public static class HttpRequestExtensions
{
    public static bool IsOptionsMethod(this HttpRequest request)
        => HttpMethod.Options.Method.Equals(request.Method, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Checks whether the request is an <c>OPTIONS</c> request that the route also forwards downstream as <c>OPTIONS</c>.
    /// </summary>
    /// <remarks>
    /// Authentication and authorization are skipped for such requests, for example CORS preflight requests.
    /// They must not be skipped when <see cref="DownstreamRoute.DownstreamHttpMethod"/> sends the request downstream with another method,
    /// otherwise the downstream service receives an unauthenticated <c>POST</c>, <c>PUT</c>, <c>DELETE</c>, etc.
    /// </remarks>
    /// <param name="request">The upstream request.</param>
    /// <param name="route">The downstream route matched for the request.</param>
    /// <returns><see langword="true"/> if the request method is <c>OPTIONS</c> and the route does not change it; otherwise, <see langword="false"/>.</returns>
    public static bool IsForwardedAsOptions(this HttpRequest request, DownstreamRoute route)
        => request.IsOptionsMethod()
            && (string.IsNullOrEmpty(route?.DownstreamHttpMethod)
                || HttpMethod.Options.Method.Equals(route.DownstreamHttpMethod, StringComparison.OrdinalIgnoreCase));
}
