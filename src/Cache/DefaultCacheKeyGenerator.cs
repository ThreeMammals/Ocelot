using Ocelot.Configuration;
using Ocelot.Infrastructure.Extensions;
using Ocelot.Request.Middleware;

namespace Ocelot.Cache;

public class DefaultCacheKeyGenerator : ICacheKeyGenerator
{
    public const char Delimiter = '-';

    // TODO: Split the code into protected virtual methods for easier fine-tuning
    public virtual async ValueTask<string> GenerateRequestCacheKey(DownstreamRequest downstreamRequest, DownstreamRoute downstreamRoute)
    {
        var builder = new StringBuilder()
            .Append(downstreamRequest.Method)
            .Append(Delimiter)
            .Append(downstreamRequest.OriginalString);

        var options = downstreamRoute.CacheOptions ?? new();
        if (options.Header.IsNotEmpty())
        {
            var header = downstreamRequest.Headers.TryGetValues(options.Header, out var values)
                ? string.Join(string.Empty, values)
                : string.Empty;
            builder.Append(Delimiter).Append(header);
        }

        if (!options.EnableContentHashing || !downstreamRequest.HasContent)
            return MD5Helper.GenerateMd5(builder.ToString());

        var requestContent = await downstreamRequest.Request.Content.ReadAsStringAsync();
        builder.Append(Delimiter).Append(requestContent);
        return MD5Helper.GenerateMd5(builder.ToString());
    }
}
