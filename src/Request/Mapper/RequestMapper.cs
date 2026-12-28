using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using Ocelot.Configuration;

namespace Ocelot.Request.Mapper;

public class RequestMapper : IRequestMapper
{
    private static readonly HashSet<string> UnsupportedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        HeaderNames.Host,
        HeaderNames.TransferEncoding
    };
    private const string ProxyAuthorization = "Proxy-Authorization";
    private static readonly HashSet<string> ContentHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        HeaderNames.ContentDisposition,
        HeaderNames.ContentEncoding,
        HeaderNames.ContentLanguage,
        HeaderNames.ContentLength,
        HeaderNames.ContentLocation,
        HeaderNames.ContentMD5,
        HeaderNames.ContentRange,
    };

    public HttpRequestMessage Map(HttpRequest request, DownstreamRoute downstreamRoute)
    {
        var requestMessage = new HttpRequestMessage
        {
            Content = MapContent(request),
            Method = MapMethod(request, downstreamRoute),
            RequestUri = MapUri(request),
            Version = downstreamRoute.DownstreamHttpVersion,
            VersionPolicy = downstreamRoute.DownstreamHttpVersionPolicy,
        };

        MapHeaders(request, requestMessage, downstreamRoute);
        return requestMessage;
    }

    private static HttpContent MapContent(HttpRequest request)
    {
        HttpContent content;

        // No content if we have no body or if the request has no content according to RFC 2616 section 4.3
        if (request.Body == null
            || (!request.ContentLength.HasValue && StringValues.IsNullOrEmpty(request.Headers.TransferEncoding)))
        {
            return null;
        }

        content = request.ContentLength is 0
            ? new ByteArrayContent(Array.Empty<byte>()) 
            : new StreamHttpContent(request.HttpContext);

        AddContentHeaders(request, content);

        return content;
    }

    private static void AddContentHeaders(HttpRequest request, HttpContent content)
    {
        if (!string.IsNullOrEmpty(request.ContentType))
        {
            content.Headers
                .TryAddWithoutValidation(HeaderNames.ContentType, [request.ContentType]);
        }

        // The performance might be improved by retrieving the matching headers from the request
        // instead of calling request.Headers.TryGetValue for each used content header
        var matchingHeaders = ContentHeaders.Where(request.Headers.ContainsKey);

        foreach (var key in matchingHeaders)
        {
            if (!request.Headers.TryGetValue(key, out var value))
            {
                continue;
            }

            content.Headers.TryAddWithoutValidation(key, value.ToArray());
        }
    }

    private static HttpMethod MapMethod(HttpRequest request, DownstreamRoute downstreamRoute) => 
        !string.IsNullOrEmpty(downstreamRoute?.DownstreamHttpMethod) ? 
            new HttpMethod(downstreamRoute.DownstreamHttpMethod) : new HttpMethod(request.Method);

    // TODO Review this method, request.GetEncodedUrl() could throw a NullReferenceException
    private static Uri MapUri(HttpRequest request) => new(request.GetEncodedUrl());

    private static void MapHeaders(HttpRequest request, HttpRequestMessage requestMessage, DownstreamRoute downstreamRoute)
    {
        foreach (var header in request.Headers)
        {
            if (IsSupportedHeader(header, downstreamRoute))
            {
                requestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }
        }
    }

    private static bool IsSupportedHeader(KeyValuePair<string, StringValues> header, DownstreamRoute downstreamRoute)
    {
        if (UnsupportedHeaders.Contains(header.Key) ||
            HeaderNames.ProxyAuthorization.Equals(header.Key, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (downstreamRoute?.HttpHandlerOptions?.HideCredentials == true &&
            HeaderNames.Authorization.Equals(header.Key, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }
}
