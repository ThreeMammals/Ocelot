using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.DownstreamUrlCreator;
using Ocelot.Request.Middleware;
using Ocelot.Values;

namespace Ocelot.UnitTests.DownstreamUrlCreator;

public class DefaultDownstreamPathFormatterTests : UnitTest
{
    [Fact]
    public void Replace_should_replace_placeholder_values()
    {
        var formatter = new DefaultDownstreamPathFormatter();
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new("{version}", "1"),
            new("{id}", "42"),
        };

        var result = formatter.Replace("/api/v{version}/{id}", placeholders);

        result.Value.ShouldBe("/api/v1/42");
    }

    [Fact]
    public void Format_should_set_path_and_remove_consumed_query_parameters()
    {
        // Arrange
        var formatter = new DefaultDownstreamPathFormatter();
        var downstreamRequest = new DownstreamRequest(new HttpRequestMessage(
            HttpMethod.Get,
            "http://localhost/products?version=1&source=client"));
        var downstreamRoute = new DownstreamRouteBuilder().Build();
        var configuration = new InternalConfiguration();
        var placeholders = new List<PlaceholderNameAndValue> { new("{version}", "1") };

        // Act
        formatter.Format(
            downstreamRequest,
            downstreamRoute,
            configuration,
            placeholders,
            new DownstreamPath("/api/products/1"));

        // Assert
        downstreamRequest.AbsolutePath.ShouldBe("/api/products/1");
        downstreamRequest.Query.ShouldBe("?source=client");
    }

    [Fact]
    public void Format_should_move_downstream_query_and_merge_remaining_parameters()
    {
        // Arrange
        var formatter = new DefaultDownstreamPathFormatter();
        var downstreamRequest = new DownstreamRequest(new HttpRequestMessage(
            HttpMethod.Get,
            "http://localhost/users?userId=42&source=client"));
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new("{userId}", "42"),
        };

        // Act
        formatter.Format(
            downstreamRequest,
            new DownstreamRouteBuilder().Build(),
            new InternalConfiguration(),
            placeholders,
            new DownstreamPath("/persons?personId=42"));

        // Assert
        downstreamRequest.AbsolutePath.ShouldBe("/persons");
        downstreamRequest.Query.ShouldBe("?personId=42&source=client");
    }

    [Fact]
    public void Format_should_preserve_catch_all_query_without_duplicates()
    {
        // Arrange
        var formatter = new DefaultDownstreamPathFormatter();
        var downstreamRequest = new DownstreamRequest(new HttpRequestMessage(
            HttpMethod.Get,
            "http://localhost/contracts?projectNumber=45&active=true"));
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new("{query}", "projectNumber=45&active=true"),
        };

        // Act
        formatter.Format(
            downstreamRequest,
            new DownstreamRouteBuilder().Build(),
            new InternalConfiguration(),
            placeholders,
            new DownstreamPath("/api/contracts?projectNumber=45&active=true"));

        // Assert
        downstreamRequest.AbsolutePath.ShouldBe("/api/contracts");
        downstreamRequest.Query.ShouldBe("?projectNumber=45&active=true");
    }

    [Fact]
    public void Format_should_keep_query_on_downstream_path_when_request_has_no_query()
    {
        // Arrange
        var formatter = new DefaultDownstreamPathFormatter();
        var downstreamRequest = new DownstreamRequest();

        // Act
        formatter.Format(
            downstreamRequest,
            new DownstreamRouteBuilder().Build(),
            new InternalConfiguration(),
            Array.Empty<PlaceholderNameAndValue>(),
            new DownstreamPath("/api/products?source=route"));

        // Assert
        downstreamRequest.AbsolutePath.ShouldBe("/api/products");
        downstreamRequest.Query.ShouldBe("?source=route");
    }

    [Fact]
    public void RemoveConsumedQuery_should_return_request_query_when_placeholders_are_empty()
    {
        var request = new DownstreamRequest(new HttpRequestMessage(
            HttpMethod.Get,
            "http://localhost/products?source=client"));

        var result = DefaultDownstreamPathFormatterTestWrapper.RemoveConsumedQuery(
            request,
            Array.Empty<PlaceholderNameAndValue>());

        result.ShouldBe("?source=client");
    }

    [Fact]
    public void RemoveConsumedQuery_should_return_empty_query_when_request_has_no_query()
    {
        var request = new DownstreamRequest(new HttpRequestMessage(
            HttpMethod.Get,
            "http://localhost/products"));
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new("{source}", "client"),
        };

        var result = DefaultDownstreamPathFormatterTestWrapper.RemoveConsumedQuery(
            request,
            placeholders);

        result.ShouldBe(string.Empty);
    }

    [Fact]
    public void RemoveConsumedQuery_should_preserve_nonmatching_placeholder_query()
    {
        var request = new DownstreamRequest(new HttpRequestMessage(
            HttpMethod.Get,
            "http://localhost/products?source=client"));
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new("{unused}", "value"),
        };

        var result = DefaultDownstreamPathFormatterTestWrapper.RemoveConsumedQuery(
            request,
            placeholders);

        result.ShouldBe("?source=client");
    }

    [Fact]
    public void RemoveConsumedQuery_should_remove_matching_placeholder_query()
    {
        var request = new DownstreamRequest(new HttpRequestMessage(
            HttpMethod.Get,
            "http://localhost/products?source=client"));
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new("{source}", "client"),
        };

        var result = DefaultDownstreamPathFormatterTestWrapper.RemoveConsumedQuery(
            request,
            placeholders);

        result.ShouldBe(string.Empty);
    }

    [Theory]
    [InlineData("/api/resource?param=value", "/api/resource")]
    [InlineData("/api/resource", "/api/resource")]
    [InlineData("", "")]
    public void GetPath_should_cover_question_mark_branches(
        string input,
        string expected)
    {
        var result = DefaultDownstreamPathFormatterTestWrapper.Path(input);

        result.ToString().ShouldBe(expected);
    }

    [Theory]
    [InlineData("/api/resource?param=value", "?param=value")]
    [InlineData("/api/resource", "")]
    [InlineData("", "")]
    [InlineData("?", "?")]
    public void GetQueryString_should_cover_question_mark_branches(
        string input,
        string expected)
    {
        var result = DefaultDownstreamPathFormatterTestWrapper.Query(input);

        result.ToString().ShouldBe(expected);
    }
}

internal class DefaultDownstreamPathFormatterTestWrapper : DefaultDownstreamPathFormatter
{
    public static ReadOnlySpan<char> Path(ReadOnlySpan<char> path) => GetPath(path);

    public static ReadOnlySpan<char> Query(ReadOnlySpan<char> path) => GetQueryString(path);

    public static string RemoveConsumedQuery(
        DownstreamRequest request,
        IReadOnlyList<PlaceholderNameAndValue> placeholders)
        => RemoveQueryStringParametersThatHaveBeenUsedInTemplate(request, placeholders);
}
