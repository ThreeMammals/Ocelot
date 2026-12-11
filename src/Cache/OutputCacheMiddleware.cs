using Microsoft.AspNetCore.Http;
using Ocelot.Logging;
using Ocelot.Middleware;

namespace Ocelot.Cache;

public class OutputCacheMiddleware : OcelotMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IOcelotCache<CachedResponse> _outputCache;
    private readonly ICacheKeyGenerator _cacheGenerator;

    public OutputCacheMiddleware(RequestDelegate next,
        IOcelotLoggerFactory loggerFactory,
        IOcelotCache<CachedResponse> outputCache,
        ICacheKeyGenerator cacheGenerator)
        : base(loggerFactory.CreateLogger<OutputCacheMiddleware>())
    {
        _next = next;
        _outputCache = outputCache;
        _cacheGenerator = cacheGenerator;
    }

    public async Task Invoke(HttpContext context)
    {
        var downstreamRoute = context.Items.DownstreamRoute();
        var options = downstreamRoute.CacheOptions;
        if (!options.UseCache)
        {
            await _next.Invoke(context);
            return;
        }

        var downstreamRequest = context.Items.DownstreamRequest();
        var downstreamUrlKey = $"{downstreamRequest.Method}-{downstreamRequest.OriginalString}";
        var downStreamRequestCacheKey = await _cacheGenerator.GenerateRequestCacheKey(downstreamRequest, downstreamRoute);

        Logger.LogDebug(() => $"Started checking cache for the '{downstreamUrlKey}' key.");
        var cached = _outputCache.Get(downStreamRequestCacheKey, options.Region);
        if (cached != null)
        {
            Logger.LogDebug(() => $"Cache entry exists for the '{downstreamUrlKey}' key.");
            var response = CreateHttpResponseMessage(cached);
            context.Items.UpsertDownstreamResponse(response);
            Logger.LogDebug(() => $"Finished returning of cached response for the '{downstreamUrlKey}' key.");
            return;
        }

        Logger.LogDebug(() => $"No response cached for the '{downstreamUrlKey}' key.");

        await _next.Invoke(context);

        if (context.Items.Errors().Count > 0)
        {
            Logger.LogDebug(() => $"There was a pipeline error for the '{downstreamUrlKey}' key.");
            return;
        }

        if (IsStatusToBeCached(context, out var downstreamResponse))
        {
            cached = await CreateCachedResponse(downstreamResponse);
            var ttl = TimeSpan.FromSeconds(options.TtlSeconds);
            _outputCache.Add(downStreamRequestCacheKey, cached, options.Region, ttl);
            Logger.LogDebug(() => $"Finished response added to cache for the '{downstreamUrlKey}' key.");
        }
        else
        {
            Logger.LogDebug(() => $"HTTP request failed: could not create cache for the '{downstreamUrlKey}' key.");
        }
    }

    protected virtual bool IsStatusToBeCached(HttpContext context, out DownstreamResponse response)
    {
        response = context.Items.DownstreamResponse();
        return true; // All statuses will be cached
    }

    protected virtual DownstreamResponse CreateHttpResponseMessage(CachedResponse cached)
    {
        var content = new MemoryStream(Convert.FromBase64String(cached.Body));
        var streamContent = new StreamContent(content);
        foreach (var header in cached.ContentHeaders)
        {
            streamContent.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return new DownstreamResponse(streamContent, cached.StatusCode, cached.Headers.ToList(), cached.ReasonPhrase);
    }

    protected virtual async Task<CachedResponse> CreateCachedResponse(DownstreamResponse response)
    {
        if (response == null)
            return null;

        var statusCode = response.StatusCode;
        var headers = response.Headers.ToDictionary(v => v.Key, v => v.Values);
        string body = null;

        if (response.Content != null)
        {
            var content = await response.Content.ReadAsByteArrayAsync();
            body = Convert.ToBase64String(content);
        }

        var contentHeaders = response?.Content?.Headers.ToDictionary(v => v.Key, v => v.Value);
        var cached = new CachedResponse(statusCode, headers, body, contentHeaders, response.ReasonPhrase);
        return cached;
    }
}
