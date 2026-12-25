using Microsoft.AspNetCore.WebUtilities;
using Ocelot.Configuration;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Infrastructure.Extensions;
using Ocelot.Request.Middleware;
using Ocelot.Values;
using System.Web;
using System.Text;

namespace Ocelot.DownstreamUrlCreator;

public class DefaultDownstreamPathFormatter : IDownstreamPathFormatter
{
    private const char Ampersand = '&';
    private const char QuestionMark = '?';

    public virtual DownstreamPath Replace(
        string downstreamPathTemplate,
        IReadOnlyList<PlaceholderNameAndValue> placeholders)
    {
        var downstreamPath = new StringBuilder(downstreamPathTemplate);
        foreach (var placeholder in placeholders)
        {
            downstreamPath.Replace(placeholder.Name, placeholder.Value);
        }
        return new(downstreamPath.ToString());
    }

    public virtual void Format(
        DownstreamRequest downstreamRequest,
        DownstreamRoute downstreamRoute,
        IInternalConfiguration configuration,
        IReadOnlyList<PlaceholderNameAndValue> placeholders,
        DownstreamPath downstreamPath)
    {
        var path = downstreamPath.Value;
        if (path.Contains(QuestionMark))
        {
            downstreamRequest.AbsolutePath = GetPath(path).ToString();
            var newQuery = GetQueryString(path).ToString();
            downstreamRequest.Query = string.IsNullOrEmpty(downstreamRequest.Query)
                ? newQuery
                : MergeQueryStringsWithoutDuplicateValues(downstreamRequest.Query, newQuery, placeholders);
        }
        else
        {
            downstreamRequest.AbsolutePath = path;
            downstreamRequest.Query = RemoveQueryStringParametersThatHaveBeenUsedInTemplate(downstreamRequest, placeholders);
        }

    }

    protected static string MergeQueryStringsWithoutDuplicateValues(
        string queryString,
        string newQueryString,
        IReadOnlyList<PlaceholderNameAndValue> placeholders)
    {
        newQueryString = newQueryString.Replace(QuestionMark, Ampersand);
        var queries = HttpUtility.ParseQueryString(queryString);
        var newQueries = HttpUtility.ParseQueryString(newQueryString);

        var placeholderKeys = new HashSet<string>(placeholders.Select(p => p.Key));
        foreach (var queryKey in queries.AllKeys.Where(placeholderKeys.Contains))
        {
            queries.Remove(queryKey);
        }

        var parameters = newQueries.AllKeys
            .Where(key => key.IsNotEmpty())
            .ToDictionary(key => key, key => newQueries[key]);

        _ = queries.AllKeys
            .Where(key => key.IsNotEmpty() && !parameters.ContainsKey(key))
            .All(key => parameters.TryAdd(key, queries[key]));

        return QueryHelpers.AddQueryString(string.Empty, parameters);
    }

    protected static string RemoveQueryStringParametersThatHaveBeenUsedInTemplate(
        DownstreamRequest request,
        IReadOnlyList<PlaceholderNameAndValue> templatePlaceholders)
    {
        if (templatePlaceholders.Count == 0 || request.Query.IsEmpty())
        {
            return request.Query;
        }

        var query = QueryHelpers.ParseQuery(request.Query);
        foreach (var placeholder in templatePlaceholders)
        {
            if (query.ContainsKey(placeholder.Key))
            {
                query.Remove(placeholder.Key);
            }
        }

        return QueryHelpers.AddQueryString(string.Empty, query);
    }

    protected static ReadOnlySpan<char> GetPath(ReadOnlySpan<char> downstreamPath)
    {
        int length = downstreamPath.IndexOf(QuestionMark);
        return length >= 0
            ? downstreamPath[..length]
            : downstreamPath;
    }

    protected static ReadOnlySpan<char> GetQueryString(ReadOnlySpan<char> downstreamPath)
    {
        int startIndex = downstreamPath.IndexOf(QuestionMark);
        return startIndex >= 0
            ? downstreamPath[startIndex..]
            : ReadOnlySpan<char>.Empty;
    }
}
