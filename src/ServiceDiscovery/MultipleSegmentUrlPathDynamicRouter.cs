using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Ocelot.Configuration.File;
using Ocelot.DependencyInjection;
using Ocelot.Infrastructure.Extensions;

namespace Ocelot.ServiceDiscovery;

/// <summary>
/// Dynamic routing utilities that use multiple URL path segments as a service name.
/// </summary>
/// <param name="contextAccessor">The current <see cref="HttpContext"/> to access.</param>
/// <param name="configuration">The current configuration provider.</param>
/// <param name="options">User defined options.</param>
/// <param name="globalOptions">The live global configuration options.</param>
public class MultipleSegmentUrlPathDynamicRouter(
    IHttpContextAccessor contextAccessor, IConfiguration configuration,
    IOptions<MultipleSegmentUrlPathDynamicRouterOptions> options = null,
    IOptionsMonitor<FileGlobalConfiguration> globalOptions = null)
    : UrlPathDynamicRouter(contextAccessor)
{
    public static class Headers
    {
        public const string Ocelot_DynamicRouting_UrlPath_Delimiter = "Ocelot-DynamicRouting-UrlPath-Delimiter";
        public const string Ocelot_DynamicRouting_UrlPath_Segments = "Ocelot-DynamicRouting-UrlPath-Segments";
    }

    public const char Percent = '%';
    public const char DefaultDelimiter = '$';
    public const int DefaultSegments = 0;

    protected virtual char Delimiter
        => configuration?.OcelotGlobalProperty<char?>(OptionPath(nameof(FileDynamicRoutingUrlPathOptions.Delimiter)))
            ?? globalOptions?.CurrentValue?.DynamicRouting?.UrlPath?.Delimiter
            ?? options?.Value?.Delimiter
            ?? DefaultDelimiter;

    protected virtual int Segments
        => configuration?.OcelotGlobalProperty<int?>(OptionPath(nameof(FileDynamicRoutingUrlPathOptions.Segments)))
            ?? globalOptions?.CurrentValue?.DynamicRouting?.UrlPath?.Segments
            ?? options?.Value?.Segments
            ?? DefaultSegments;

    protected virtual bool IsHeaderManagement
        => configuration?.OcelotGlobalProperty<bool?>(OptionPath(nameof(FileDynamicRoutingUrlPathOptions.Headers)))
            ?? globalOptions?.CurrentValue?.DynamicRouting?.UrlPath?.Headers
            ?? options?.Value?.Headers
            ?? false;

    private static string OptionPath(string option)
        => string.Concat(nameof(MultipleSegmentUrlPathDynamicRouter), ":", option);

    public override string GetDownstreamPath(string upstreamUrlPath)
    {
        ReadOnlySpan<char> path = Decode(upstreamUrlPath);
        if (path.Length <= 1)
            return SlashStr;

        int index = FindDelimiter(path);
        if (index < 0)
            return base.GetDownstreamPath(path.ToString());

        var downstreamPath = path[++index..];
        return downstreamPath.Length == 0 || downstreamPath[0] == Slash
            ? downstreamPath.Length == 0 ? SlashStr : downstreamPath.ToString()
            : string.Concat(SlashStr.AsSpan(), downstreamPath); // ensure downstream path starts with a slash
    }

    public override ServiceInfo GetServiceName(string upstreamUrlPath)
    {
        ReadOnlySpan<char> path = Decode(upstreamUrlPath);
        if (path.Length <= 1)
            return base.GetServiceName(path.ToString());

        int index = FindDelimiter(path);
        if (index < 0)
            return base.GetServiceName(path.ToString());

        ReadOnlySpan<char> service = path[1..index].TrimEnd(Slash);
        int dot = service.IndexOf(Dot);
        return dot != -1
            ? new(service[(dot + 1)..], service[..dot])
            : new(service);
    }

    protected virtual int FindDelimiter(ReadOnlySpan<char> upstreamUrlPath)
    {
        int segments = Segments;
        bool isHeaderManagement = IsHeaderManagement;
        if (isHeaderManagement
            && Request.Headers.TryGetValue(Headers.Ocelot_DynamicRouting_UrlPath_Segments, out var headerSegments)
            && int.TryParse(headerSegments, out int segmentCount) && segmentCount >= 0)
        {
            segments = segmentCount;
        }

        if (segments > 0)
        {
            int count = 0;
            for (int pos = 1; pos < upstreamUrlPath.Length; pos++)
            {
                if (upstreamUrlPath[pos] == Slash && ++count == segments)
                    return pos;
            }
            return -1;
        }

        char delimiter = Delimiter;
        if (isHeaderManagement
            && Request.Headers.TryGetValue(Headers.Ocelot_DynamicRouting_UrlPath_Delimiter, out var header))
        {
            var decoded = Decode(header);
            if (!decoded.IsEmpty && decoded[0] != Slash)
                delimiter = decoded[0];
        }

        if (delimiter == Slash)
            delimiter = DefaultDelimiter;
        int index = upstreamUrlPath[1..].IndexOf(delimiter);
        return index < 0 ? -1 : ++index;
    }

    protected virtual ReadOnlySpan<char> Decode(string value)
    {
        if (value.IsEmpty())
            return [];

        ReadOnlySpan<char> val = value.AsSpan();
        return val.IndexOf(Percent) < 0
            ? val
            : Uri.UnescapeDataString(value).AsSpan();
    }
}

public class MultipleSegmentUrlPathDynamicRouterOptions : FileDynamicRoutingUrlPathOptions
{
    public MultipleSegmentUrlPathDynamicRouterOptions()
    {
        Delimiter = MultipleSegmentUrlPathDynamicRouter.DefaultDelimiter;
        Headers = false;
    }

    public MultipleSegmentUrlPathDynamicRouterOptions(char delimiter)
        => Delimiter = delimiter;

    public MultipleSegmentUrlPathDynamicRouterOptions(bool isHeaderManagement)
        => Headers = isHeaderManagement;

    public MultipleSegmentUrlPathDynamicRouterOptions(int segments)
        => Segments = segments;

    public MultipleSegmentUrlPathDynamicRouterOptions(char delimiter, bool isHeaderManagement)
    {
        Delimiter = delimiter;
        Headers = isHeaderManagement;
    }
}
