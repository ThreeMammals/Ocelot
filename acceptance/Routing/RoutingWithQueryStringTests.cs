using Microsoft.AspNetCore.Http;
using System.Web;

namespace Ocelot.Acceptance.Routing;

public sealed class RoutingWithQueryStringTests : Steps
{
    [Fact]
    public async Task Should_return_response_200_with_query_string_template()
    {
        var subscriptionId = Guid.NewGuid().ToString();
        var unitId = Guid.NewGuid().ToString();
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/api/units/{subscriptionId}/{unitId}/updates",
            "/api/subscriptions/{subscriptionId}/updates?unitId={unitId}");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, $"/api/subscriptions/{subscriptionId}/updates", "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/api/units/{subscriptionId}/{unitId}/updates");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from Laura");
        ThenTheDownstreamUrlPathShouldBe($"/api/subscriptions/{subscriptionId}/updates");
        ThenTheDownstreamUrlQueryStringShouldBe($"?unitId={unitId}");
    }

    [Theory]
    [Trait("Bug", "952")] // https://github.com/ThreeMammals/Ocelot/issues/952
    [InlineData("")]
    [InlineData("&x=xxx")]
    public async Task Should_return_200_with_query_string_template_different_keys(string additionalParams)
    {
        var subscriptionId = Guid.NewGuid().ToString();
        var unitId = Guid.NewGuid().ToString();
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/api/units/{subscriptionId}/updates?unit={unit}",
            "/api/subscriptions/{subscriptionId}/updates?unitId={unit}");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, $"/api/subscriptions/{subscriptionId}/updates", "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/api/units/{subscriptionId}/updates?unit={unitId}{additionalParams}");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from Laura");
        ThenTheDownstreamUrlPathShouldBe($"/api/subscriptions/{subscriptionId}/updates");
        ThenTheDownstreamUrlQueryStringShouldBe($"?unitId={unitId}{additionalParams}");
    }

    [Fact]
    [Trait("Bug", "952")] // https://github.com/ThreeMammals/Ocelot/issues/952
    public async Task Should_map_query_parameters_with_different_names()
    {
        const string userId = "webley";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/users?userId={userId}",
            "/persons?personId={userId}");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/persons", "Hello from @webley");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/users?userId={userId}");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from @webley");
        ThenTheDownstreamUrlPathShouldBe("/persons");
        ThenTheDownstreamUrlQueryStringShouldBe($"?personId={userId}");
    }

    [Fact]
    [Trait("Bug", "952")] // https://github.com/ThreeMammals/Ocelot/issues/952
    public async Task Should_map_query_parameters_with_different_names_and_save_old_param_if_placeholder_and_param_names_differ()
    {
        const string uid = "webley";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/users?userId={uid}",
            "/persons?personId={uid}");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/persons", "Hello from @webley");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/users?userId={uid}");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from @webley");
        ThenTheDownstreamUrlPathShouldBe("/persons");
        ThenTheDownstreamUrlQueryStringShouldBe($"?personId={uid}&userId={uid}");
    }

    [Fact]
    [Trait("Bug", "952")] // https://github.com/ThreeMammals/Ocelot/issues/952
    public async Task Should_map_query_parameters_with_different_names_and_save_old_param_if_placeholder_and_param_names_differ_case_sensitive()
    {
        const string userid = "webley";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/users?userId={userid}",
            "/persons?personId={userid}");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/persons", "Hello from @webley");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/users?userId={userid}");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from @webley");
        ThenTheDownstreamUrlPathShouldBe("/persons");
        ThenTheDownstreamUrlQueryStringShouldBe($"?personId={userid}&userId={userid}");
    }

    [Theory]
    [Trait("Bug", "1174")] // https://github.com/ThreeMammals/Ocelot/issues/1174
    [InlineData("projectNumber=45&startDate=2019-12-12&endDate=2019-12-12", "?projectNumber=45&startDate=2019-12-12&endDate=2019-12-12")]
    [InlineData("$filter=ProjectNumber eq 45 and DateOfSale ge 2020-03-01T00:00:00z and DateOfSale le 2020-03-15T00:00:00z", "?$filter=ProjectNumber%20eq%2045%20and%20DateOfSale%20ge%202020-03-01T00%3A00%3A00z%20and%20DateOfSale%20le%202020-03-15T00%3A00%3A00z")]
    public async Task Should_return_200_and_forward_query_parameters_without_duplicates(string everythingelse, string expected)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/contracts?{everythingelse}",
            "/api/contracts?{everythingelse}");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, $"/api/contracts", "Hello from @sunilk3");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/contracts?{everythingelse}");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from @sunilk3");
        ThenTheDownstreamUrlPathShouldBe("/api/contracts");
        ThenTheDownstreamUrlQueryStringShouldBe(expected);
    }

    [Fact]
    [Trait("Bug", "548")] // https://github.com/ThreeMammals/Ocelot/issues/548
    [Trait("Commit", "00a6000")] // https://github.com/ThreeMammals/Ocelot/commit/00a600064deea0877058d04e6189d7e0278c99a5
    [Trait("Release", "10.0.4")]
    public async Task Should_return_response_200_with_odata_query_string()
    {
        var subscriptionId = Guid.NewGuid().ToString();
        var unitId = Guid.NewGuid().ToString();
        var port = PortFinder.GetRandomPort();
        var route = GivenCatchAllRoute(port);
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/odata/customers", "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway("/odata/customers?$filter=Name eq 'Sam' ");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from Laura");
        ThenTheDownstreamUrlPathShouldBe("/odata/customers");
        ThenTheDownstreamUrlQueryStringShouldBe("?$filter=Name%20eq%20%27Sam%27");
    }

    [Fact]
    [Trait("Feat", "467")] // https://github.com/ThreeMammals/Ocelot/pull/467
    public async Task Should_return_response_200_with_query_string_upstream_template()
    {
        var subscriptionId = Guid.NewGuid().ToString();
        var unitId = Guid.NewGuid().ToString();
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/api/subscriptions/{subscriptionId}/updates?unitId={unitId}",
            "/api/units/{subscriptionId}/{unitId}/updates");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, $"/api/units/{subscriptionId}/{unitId}/updates", "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/api/subscriptions/{subscriptionId}/updates?unitId={unitId}");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from Laura");
        ThenTheDownstreamUrlPathShouldBe($"/api/units/{subscriptionId}/{unitId}/updates");
        ThenTheDownstreamUrlQueryStringShouldBe(string.Empty);
    }

    [Fact]
    [Trait("Feat", "467")] // https://github.com/ThreeMammals/Ocelot/pull/467
    public async Task Should_return_response_404_with_query_string_upstream_template_no_query_string()
    {
        var subscriptionId = Guid.NewGuid().ToString();
        var unitId = Guid.NewGuid().ToString();
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/api/subscriptions/{subscriptionId}/updates?unitId={unitId}",
            "/api/units/{subscriptionId}/{unitId}/updates");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, $"/api/units/{subscriptionId}/{unitId}/updates", "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/api/subscriptions/{subscriptionId}/updates");
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Feat", "467")] // https://github.com/ThreeMammals/Ocelot/pull/467
    public async Task Should_return_response_404_with_query_string_upstream_template_different_query_string()
    {
        var subscriptionId = Guid.NewGuid().ToString();
        var unitId = Guid.NewGuid().ToString();
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/api/subscriptions/{subscriptionId}/updates?unitId={unitId}",
            "/api/units/{subscriptionId}/{unitId}/updates");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, $"/api/units/{subscriptionId}/{unitId}/updates", "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/api/subscriptions/{subscriptionId}/updates?test=1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Feat", "467")] // https://github.com/ThreeMammals/Ocelot/pull/467
    public async Task Should_return_response_200_with_query_string_upstream_template_multiple_params()
    {
        var subscriptionId = Guid.NewGuid().ToString();
        var unitId = Guid.NewGuid().ToString();
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/api/subscriptions/{subscriptionId}/updates?unitId={unitId}",
            "/api/units/{subscriptionId}/{unitId}/updates");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, $"/api/units/{subscriptionId}/{unitId}/updates", "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/api/subscriptions/{subscriptionId}/updates?unitId={unitId}&productId=1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from Laura");
        ThenTheDownstreamUrlPathShouldBe($"/api/units/{subscriptionId}/{unitId}/updates");
        ThenTheDownstreamUrlQueryStringShouldBe("?productId=1");
    }

    [Fact]
    [Trait("Bug", "2002")] // https://github.com/ThreeMammals/Ocelot/issues/2002
    [Trait("Commit", "a034e8c")] // https://github.com/ThreeMammals/Ocelot/commit/a034e8c1e3fc23a086ad10000c85615b9696a43e
    [Trait("Release", "23.3.0")]
    public async Task Should_map_when_query_parameters_has_same_names_with_placeholder()
    {
        const string username = "bbenameur";
        const string groupName = "Paris";
        const string roleid = "123456";
        const string everything = "something=9874565";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            "/WeatherForecast/{roleid}/groups?username={username}&groupName={groupName}&{everything}",
            "/account/{username}/groups/{groupName}/roles?roleId={roleid}&{everything}");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, $"/account/{username}/groups/{groupName}/roles", "Hello from Béchir");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/WeatherForecast/{roleid}/groups?username={username}&groupName={groupName}&{everything}");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from Béchir");
        ThenTheDownstreamUrlPathShouldBe($"/account/{username}/groups/{groupName}/roles");
        ThenTheDownstreamUrlQueryStringShouldBe($"?roleId={roleid}&{everything}");
    }

    /// <summary>
    /// To reproduce 1288: query string should contain the placeholder name and value.
    /// </summary>
    [Fact]
    [Trait("Bug", "1288")] // https://github.com/ThreeMammals/Ocelot/issues/1288
    public async Task Should_copy_query_string_to_downstream_path()
    {
        var idName = "id";
        var idValue = "3";
        var queryName = idName + "1";
        var queryValue = "2" + idValue + "12";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port,
            $"/safe/{{{idName}}}",
            $"/cpx/t1/{{{idName}}}");
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, $"/cpx/t1/{idValue}", "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway($"/safe/{idValue}?{queryName}={queryValue}");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from Laura");
        ThenTheDownstreamUrlPathShouldBe($"/cpx/t1/{idValue}");
        ThenTheDownstreamUrlQueryStringShouldBe($"?{queryName}={queryValue}");
    }

    #region PR 2351
    [Fact]
    [Trait("PR", "2351")] // https://github.com/ThreeMammals/Ocelot/pull/2351
    [Trait("Bug", "2346")] // https://github.com/ThreeMammals/Ocelot/issues/2346
    public async Task Should_not_corrupt_query_parameter_names_containing_id_when_route_has_id_placeholder_as_a_Catch_All_Query_String()
    {
        const string customer_id = "12345";
        var port = PortFinder.GetRandomPort();
        var route1 = GivenRoute(port,
            upstream: "/finance/v1/payment-methods?{id}",
            downstream: "/v1/payment-methods?{id}");
        var route2 = GivenRoute(port,
            upstream: "/finance/v1/payment-methods",
            downstream: "/v1/payment-methods");
        var configuration = GivenConfiguration(route1, route2);
        var query = $"?{nameof(customer_id)}={customer_id}";
        GivenThereIsAServiceRunningOn(port, "/v1/payment-methods", "Hello from Bhargav");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway(route1.UpstreamPathTemplate.Replace("?{id}", query));
        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseBodyShouldBe("Hello from Bhargav");
        ThenTheDownstreamUrlPathShouldBe("/v1/payment-methods");
        ThenTheDownstreamUrlQueryStringShouldBe(query);
        await WhenIGetUrlOnTheApiGateway(route2.UpstreamPathTemplate);
        ThenTheStatusCodeShouldBeOk();
        ThenTheDownstreamUrlPathShouldBe("/v1/payment-methods");
        ThenTheDownstreamUrlQueryStringShouldBe(string.Empty);
    }

    [Theory]
    [Trait("PR", "2351")] // https://github.com/ThreeMammals/Ocelot/pull/2351
    [Trait("Bug", "2346")] // https://github.com/ThreeMammals/Ocelot/issues/2346
    [InlineData("/finance/v1/payment-methods/{id}", "/v1/payment-methods/{id}",
        "/finance/v1/payment-methods/?customer_id=123",
        "/v1/payment-methods/", "?customer_id=123")]
    [InlineData("/finance/v1/payment-methods/{id}/orders/{oid}", "/v1/orders/{id}/{oid}",
        "/finance/v1/payment-methods/1/orders/2?id=1&oid=2&orderid=3&customer_id=4",
        "/v1/orders/1/2", "?orderid=3&customer_id=4")]
    [InlineData("/finance/v1/users/{customer_id}", "/v1/users/{customer_id}",
        "/finance/v1/users/123?id=999&customer_id=x",
        "/v1/users/123", "?id=999")]
    [InlineData("/finance/v1/items/{id}/{Id}", "/v1/items/{Id}/{id}",
        "/finance/v1/items/1/2?id=3&Id=4&ID=5&extra=x",
        "/v1/items/2/1", "?extra=x")]
    [InlineData("/finance/v1/data/{id}", "/v1/data/{id}",
        "/finance/v1/data/123/?xid=1&idx=2&id=3&extra=x",
        "/v1/data/123/", "?xid=1&idx=2&extra=x")]
    [InlineData("/finance/v1/records/{id1}", "/v1/records/{id1}",
        "/finance/v1/records/123/?id1=1&id10=10&extra=x",
        "/v1/records/123/", "?id10=10&extra=x")]
    [InlineData("/finance/v1/alpha/{id}", "/v1/alpha/{id}",
        "/finance/v1/alpha/123/?id_=1&_id=2&id=3&extra=x",
        "/v1/alpha/123/", "?id_=1&_id=2&extra=x")]
    [InlineData("/finance/v2/orders/{id}", "/v2/orders/{id}",
        "/finance/v2/orders/42?status=active&customer_id=123&extra=x",
        "/v2/orders/42", "?status=active&customer_id=123&extra=x")]
    public async Task Should_not_corrupt_query_parameter_names_containing_id_when_route_has_id_placeholder(
        string upstream, string downstream, string url, string path, string query)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstream, downstream);
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, path, "Hello from Bhargav");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway(url);
        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseBodyShouldBe("Hello from Bhargav");
        ThenTheDownstreamUrlPathShouldBe(path);
        ThenTheDownstreamUrlQueryStringShouldBe(query);
    }
    #endregion of PR 2351

    [Theory]
    [InlineData("/api/orders/?top={top}", "/api/v2/orders?top={top}", "/api/orders/?top=5", "/api/v2/orders", "?top=5")]
    [InlineData("/api/orders/?top={top}", "/api/v2/orders?top={top}", "/api/orders?top=5", "/api/v2/orders", "?top=5")]
    [InlineData("/api/orders/?userId={uid}", "/api/v2/orders?personId={uid}", "/api/orders?userId=5", "/api/v2/orders", "?personId=5&userId=5")]
    [InlineData("/api/orders?top={top}", "/api/v2/orders?top={top}", "/api/orders/?top=5", "/api/v2/orders", "?top=5")]
    [InlineData("/api/orders?top={top}&skip={skip}", "/api/v2/orders?top={top}&skip={skip}", "/api/orders/?top=5&skip=10", "/api/v2/orders", "?top=5&skip=10")]
    [InlineData("/api/{id}/?top={top}", "/api/v2/{id}?top={top}", "/api/7?top=5", "/api/v2/7", "?top=5")]
    [InlineData("/api/orders/?top={top}", "/api/v2/orders/{top}", "/api/orders?top=5", "/api/v2/orders/5", "")]
    [InlineData("/api/orders/?{everything}", "/api/v2/orders?{everything}", "/api/orders?top=5", "/api/v2/orders", "?top=5")]
    [Trait("Bug", "2450")] // https://github.com/ThreeMammals/Ocelot/issues/2450
    [Trait("PR", "2451")] // https://github.com/ThreeMammals/Ocelot/pull/2451
    public async Task Should_replace_placeholders_when_request_and_upstream_path_template_differ_by_slash_before_query_string(
        string upstream, string downstream, string url, string path, string query)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstream, downstream);
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, path, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();
        await WhenIGetUrlOnTheApiGateway(url);
        ThenTheStatusCodeShouldBeOk();
        ThenTheResponseBodyShouldBe("Hello from Laura");
        ThenTheDownstreamUrlPathShouldBe(path);
        ThenTheDownstreamUrlQueryStringShouldBe(query);
    }

    /// <summary>
    /// OData v4.02 Part 2 URL Conventions, section 5 Query Options.
    /// Every full-URL query-options example in the specification is expected to route and forward its query string unchanged after standard URI normalization.
    /// </summary>
    /// <remarks>
    /// Docs: <see href="https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#QueryOptions">OData Version 4.02. Part 2: URL Conventions | 5 Query Options</see>.
    /// </remarks>
    [Theory(DisplayName = "Route OData v4.02 Query Options specification examples")]
    [InlineData("/People?$filter=Age gt '50'")] // Example 56 -> Common Expression Syntax -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#CommonExpressionSyntax
    [InlineData("/Products?$filter=Name eq 'Milk'")] // Example 57 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=Name ne 'Milk'")] // Example 58 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=Name gt 'Milk'")] // Example 59 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=Name ge 'Milk'")] // Example 60 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=Name lt 'Milk'")] // Example 61 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=Name le 'Milk'")] // Example 62 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=Name eq 'Milk' and Price lt 2.55")] // Example 63 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=Name eq 'Milk' or Price lt 2.55")] // Example 64 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=not endswith(Name,'ilk')")] // Example 65 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=style has Sales.Pattern'Yellow'")] // Example 66 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=Name in ('Milk', 'Cheese')")] // Example 67 -> Logical Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#LogicalOperatorExamples
    [InlineData("/Products?$filter=Price add 2.45 eq 5.00")] // Example 68 -> Arithmetic Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ArithmeticOperatorExamples
    [InlineData("/Products?$filter=Price sub 0.55 eq 2.00")] // Example 69 -> Arithmetic Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ArithmeticOperatorExamples
    [InlineData("/Products?$filter=Price mul 2.0 eq 5.10")] // Example 70 -> Arithmetic Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ArithmeticOperatorExamples
    [InlineData("/Products?$filter=Price div 2.55 eq 1")] // Example 71 -> Arithmetic Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ArithmeticOperatorExamples
    [InlineData("/Products?$filter=Rating div 2 eq 2")] // Example 72 -> Arithmetic Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ArithmeticOperatorExamples
    [InlineData("/Products?$filter=Rating divby 2 eq 2.5")] // Example 73 -> Arithmetic Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ArithmeticOperatorExamples
    [InlineData("/Products?$filter=Rating mod 5 eq 0")] // Example 74 -> Arithmetic Operator Examples -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ArithmeticOperatorExamples
    [InlineData("/Products?$filter=(4 add 5) mod (4 sub 1) eq 0")] // Example 75 -> Grouping -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#Grouping
    [InlineData("/Customers?$filter=concat(concat(City,', '),Country) eq 'Berlin, Germany'")] // Example 76 -> concat -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#concat
    [InlineData("/Customers?$filter=contains(CompanyName,'Alfreds')")] // Example 77 -> contains -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#contains
    [InlineData("/Customers?$filter=endswith(CompanyName,'Futterkiste')")] // Example 78 -> endswith -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#endswith
    [InlineData("/Customers?$filter=indexof(CompanyName,'lfreds') eq 1")] // Example 79 -> indexof -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#indexof
    [InlineData("/Customers?$filter=length(CompanyName) eq 19")] // Example 80 -> length -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#length
    [InlineData("/Customers?$filter=startswith(CompanyName,'Alfr')")] // Example 81 -> startswith -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#startswith
    [InlineData("/Customers?$filter=substring(CompanyName,1) eq 'lfreds Futterkiste'")] // Example 82 -> substring -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#substring
    [InlineData("/Customers?$filter=substring(CompanyName,1,2) eq 'lf'")] // Example 83 -> substring -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#substring
    [InlineData("/Customers?$filter=matchespattern(CompanyName,'%5EA.*e$')")] // Example 88 -> matchespattern -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#matchespattern
    [InlineData("/Customers?$filter=matchespattern(FormattedAddress,'berg$','m')")] // Example 89 -> matchespattern -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#matchespattern
    [InlineData("/Customers?$filter=tolower(CompanyName) eq 'alfreds futterkiste'")] // Example 90 -> tolower -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#tolower
    [InlineData("/Customers?$filter=toupper(CompanyName) eq 'ALFREDS FUTTERKISTE'")] // Example 91 -> toupper -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#toupper
    [InlineData("/Customers?$filter=trim(CompanyName) eq CompanyName")] // Example 92 -> trim -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#trim
    [InlineData("/Employees?$filter=day(BirthDate) eq 8")] // Example 93 -> day -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#day
    [InlineData("/Employees?$filter=[fractionalseconds(BirthDate) lt 0.1")] // Example 94 -> fractionalseconds -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#fractionalseconds
    [InlineData("/Employees?$filter=hour(BirthDate) eq 4")] // Example 95 -> hour -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#hour
    [InlineData("/Employees?$filter=minute(BirthDate) eq 40")] // Example 96 -> minute -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#minute
    [InlineData("/Employees?$filter=month(BirthDate) eq 5")] // Example 97 -> month -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#month
    [InlineData("/Employees?$filter=second(BirthDate) eq 40")] // Example 98 -> second -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#second
    [InlineData("/Employees?$filter=year(BirthDate) eq 1971")] // Example 99 -> year -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#year
    [InlineData("/Orders?$filter=ceiling(Freight) eq 32")] // Example 100 -> ceiling -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ceiling
    [InlineData("/Orders?$filter=floor(Freight) eq 32")] // Example 101 -> floor -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#floor
    [InlineData("/Orders?$filter=round(Freight) eq 32")] // Example 102 -> round -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#round
    [InlineData("/Orders?$filter=isof(NorthwindModel.BigOrder)")] // Example 103 -> isof -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#isof
    [InlineData("/Orders?$filter=isof($it,NorthwindModel.BigOrder)")] // Example 103 -> isof -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#isof
    [InlineData("/Orders?$filter=isof(Customer,NorthwindModel.VIPCustomer)")] // Example 104 -> isof -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#isof
    [InlineData("/Orders?$filter=Items/any(d:d/Quantity gt 100)")] // Example 106 -> any -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#any
    [InlineData("/Customers?$filter=Orders/any(o:o/ShippingAddress ne Address)")] // Example 107 -> any -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#any
    [InlineData("/Categories?$expand=Products($filter=OrderItems/any(oi:oi/UnitPrice ne UnitPrice))")] // Example 108 -> any -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#any
    [InlineData("/Orders?$filter=Items/all(d:d/Quantity gt 100)")] // Example 109 -> all -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#all
    [InlineData("/ProductsByColors(colors=@c)?@c=[\"red\",\"green\"]")] // Example 111 -> Structured and Collection Literals -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#StructuredandCollectionLiterals
    [InlineData("/Price(Product=@p)?@p={\"Color\":\"red\"}")] // Example 113 -> Structured and Collection Literals -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#StructuredandCollectionLiterals
    [InlineData("/Customers(1)/EmailAddresses?$filter=endswith($it,'.com')")] // Example 114 -> $it -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#it
    [InlineData("/Customers?$expand=Orders($filter=$it/Address/City eq ShipTo/City)")] // Example 115 -> $it -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#it
    [InlineData("/Products?$filter=$it/Model.PositiveReviews()/$count ge 10")] // Example 116 -> $it -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#it
    [InlineData("/Employees?$filter=LastName eq $root/Employees('A1245')/LastName")] // Example 117 -> $root -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#root
    [InlineData("/ProductsOrderedBy(Customers=@c)?@c=[$root/Customers('ALFKI'),$root/Customers('BLAUS')]")] // Example 118 -> $root -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#root
    [InlineData("/Employees('A1245')/self.AvgRating(RatedBy=@peers)?@peers=$root/Employees/$filter(Department eq 'D1')")] // Example 119 -> $root -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#root
    [InlineData("/Customers?$select=EmailAddresses($filter=endswith($this,'.com'))")] // Example 120 -> $this -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#this
    [InlineData("/Products?$filter=Price/@Measures.Currency eq 'EUR'")] // Example 122 -> Annotation Values in Expressions -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AnnotationValuesinExpressions
    [InlineData("/Employees?$filter=@Core.Messages/any(m:m/severity eq 'error')")] // Example 123 -> Annotation Values in Expressions -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AnnotationValuesinExpressions
    [InlineData("/Products?$expand=Category")] // Example 124 -> System Query Option $expand -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionexpand
    [InlineData("/Customers?$expand=Addresses/Country")] // Example 125 -> System Query Option $expand -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionexpand
    [InlineData("/Categories?$expand=Products/$count")] // Example 126 -> System Query Option $expand -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionexpand
    [InlineData("/Categories?$expand=Products/$count($search=blue)")] // Example 127 -> System Query Option $expand -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionexpand
    [InlineData("/Categories?$expand=Products/$ref")] // Example 128 -> System Query Option $expand -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionexpand
    [InlineData("/Categories?$expand=Products/Sales.PremierProduct/$ref")] // Example 129 -> System Query Option $expand -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionexpand
    [InlineData("/Categories?$expand=Products/Sales.PremierProduct/$ref($filter=CurrentPromotion eq null)")] // Example 130 -> System Query Option $expand -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionexpand
    [InlineData("/Categories?$expand=*/$ref,Supplier")] // Example 131 -> System Query Option $expand -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionexpand
    [InlineData("/Employees?$expand=Photo")] // Example 132 -> System Query Option $expand -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionexpand
    [InlineData("/Products?$expand=$value")] // Example 133 -> System Query Option $expand -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionexpand
    [InlineData("/Categories?$expand=Products($filter=DiscontinuedDate eq null)")] // Example 134 -> Expand Options -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ExpandOptions
    [InlineData("/Employees?$expand=ReportsTo($levels=3)")] // Example 135 -> Expand Options -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ExpandOptions
    [InlineData("/Categories?$expand=*($levels=2)")] // Example 136 -> Expand Options -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ExpandOptions
    [InlineData("/Products?$select=Rating,ReleaseDate")] // Example 137 -> System Query Option $select -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionselect
    [InlineData("/Products?$select=*")] // Example 138 -> System Query Option $select -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionselect
    [InlineData("/Products?$select=Name,Description&$expand=Category($select=Name)")] // Example 139 -> System Query Option $select -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionselect
    [InlineData("/Suppliers?$select=Namespace.PreferredSupplier/AccountRepresentative,Address/Street,Address/Namespace.AddressWithLocation/Location")] // Example 140 -> System Query Option $select -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionselect
    [InlineData("/Customers?$select=ID,Addresses/$count")] // Example 141 -> System Query Option $select -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionselect
    [InlineData("/Customers?$select=ID,Addresses/$count($filter=startswith(City,'H'))")] // Example 142 -> System Query Option $select -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionselect
    [InlineData("/Products?$select=ID,Model.ActionName,Model2.*")] // Example 143 -> System Query Option $select -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionselect
    [InlineData("/Customers?$select=Address($select=City)")] // Example 144 -> Select Options -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SelectOptions
    [InlineData("/Customers?$select=Addresses($filter=startswith(City,'H');$top=5;$orderby=Country/Name,City,Street)&$expand=Addresses/Country")] // Example 145 -> Select Options -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SelectOptions
    [InlineData("/Products?$search=blue OR green")] // Example 146 -> System Query Option $search -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptionsearch
    [InlineData("/Orders(10)/Items?$select=Product/Description,Total&$filter=Total gt 100&$orderby=Total&$compute=Product/Price mul Quantity as Total")] // Example 147 -> System Query Option $compute -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#SystemQueryOptioncompute
    [InlineData("/Products?debug-mode=true")] // Example 148 -> Custom Query Options -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#CustomQueryOptions
    [InlineData("/Movies?$filter=contains(@word,Title)&@word='Black'")] // Example 149 -> Parameter Aliases -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ParameterAliases
    [InlineData("/Movies?$filter=Title eq @title&@title='Wizard of Oz'")] // Example 150 -> Parameter Aliases -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ParameterAliases
    [InlineData("/Products/Model.WithIngredients(Ingredients=@i)?@i=[\"Carrots\",\"Ginger\",\"Oranges\"]")] // Example 151 -> Parameter Aliases -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ParameterAliases
    [Trait("Bug", "2143")] // https://github.com/ThreeMammals/Ocelot/issues/2143
    [Trait("PR", "2430")] // https://github.com/ThreeMammals/Ocelot/pull/2430
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_route_OData_v4_02_QueryOptions_spec_examples(string requestUrl)
    {
        var port = PortFinder.GetRandomPort();
        // Locate the separator between the literal resource path and its query options.
        var queryIndex = requestUrl.IndexOf('?');
        // Keep the resource path literal so the generated route tests special characters in it.
        var path = requestUrl[..queryIndex];
        // Split each query option so its key can remain literal while its value becomes a placeholder.
        var options = requestUrl[(queryIndex + 1)..].Split('&');
        // Convert every concrete option value to a unique placeholder supported by route templates.
        for (var i = 0; i < options.Length; i++)
        {
            // Find where the literal option key ends and its example value begins.
            var equalsIndex = options[i].IndexOf('=');
            // Preserve the option key, but let Ocelot capture the URI-normalized value.
            options[i] = $"{options[i][..(equalsIndex + 1)]}{{query{i}}}";
        }

        var upstreamTemplate = $"{path}?{string.Join('&', options)}";
        var route = GivenRoute(port, upstreamTemplate, path);
        var configuration = GivenConfiguration(route);
        GivenThereIsAServiceRunningOn(port, path, "Hello from OData");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning();

        await WhenIGetUrlOnTheApiGateway(requestUrl);

        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheResponseBodyShouldBe("Hello from OData");
        ThenTheDownstreamUrlPathShouldBe(path);
        ThenTheDownstreamUrlQueryStringShouldDecodeTo(new Uri($"http://localhost{requestUrl}").Query);
    }

    private void GivenThereIsAServiceRunningOn(int port, string basePath, string responseBody)
    {
        handler.GivenThereIsAServiceRunningOn(port, basePath, MapStatusCode);

        Task MapStatusCode(HttpContext context)
        {
            _downstreamPath = !string.IsNullOrEmpty(context.Request.PathBase.Value)
                ? context.Request.PathBase.Value + context.Request.Path.Value
                : context.Request.Path.Value;
            _downstreamQuery = context.Request.QueryString.HasValue ? context.Request.QueryString.Value : string.Empty;
            bool oK = _downstreamPath == basePath; // || _downstreamQuery != queryString; // TODO this is strict assertion, it can be without query string
            context.Response.StatusCode = oK ? StatusCodes.Status200OK : StatusCodes.Status404NotFound;
            return context.Response.WriteAsync(oK ? responseBody : "Downstream path didn't match base path");
        }
    }

    private string _downstreamPath;
    private string _downstreamQuery;
    private void ThenTheDownstreamUrlPathShouldBe(string expected) => _downstreamPath.ShouldBe(expected);
    private void ThenTheDownstreamUrlQueryStringShouldBe(string expected) => _downstreamQuery.ShouldBe(expected);
    private void ThenTheDownstreamUrlQueryStringShouldDecodeTo(string expected)
        => HttpUtility.UrlDecode(_downstreamQuery).ShouldBe(HttpUtility.UrlDecode(expected));
}
