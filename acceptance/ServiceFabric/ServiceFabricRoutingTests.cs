using Microsoft.AspNetCore.Http;
using Ocelot.LoadBalancer.Balancers;
using System.Web;

namespace Ocelot.Acceptance.ServiceFabric;

[Trait("Feat", "2434")] // https://github.com/ThreeMammals/Ocelot/issues/2434
[Trait("PR", "2435")] // https://github.com/ThreeMammals/Ocelot/pull/2435
[Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
public sealed class ServiceFabricRoutingTests : ServiceFabricSteps
{
    private string _downstreamPath;
    private string _downstreamQuery;

    [Fact]
    public async Task Should_not_match_forward_slash_in_pattern_before_next_forward_slash()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/api/v{apiVersion}/cards", "/api/v{apiVersion}/cards")
            .WithPriority(1);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/api/v1/aaaaaaaaa/cards", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/api/v1/aaaaaaaaa/cards");
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Should_return_response_404_when_no_configuration_at_all()
    {
        GivenThereIsAConfiguration(new());
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Should_return_response_200_with_forward_slash_and_placeholder_only()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenCatchAllRoute(port);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_200_favouring_forward_slash_with_path_route()
    {
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route1 = GivenCatchAllRoute(port1);
        var route2 = GivenDefaultRoute(port2);
        var configuration = GivenServiceFabricConfiguration(route1, route2);
        GivenThereIsAServiceRunningOn(port1, "/test", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/test");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_200_favouring_forward_slash()
    {
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route1 = GivenCatchAllRoute(port1);
        var route2 = GivenDefaultRoute(port2);
        var configuration = GivenServiceFabricConfiguration(route1, route2);
        GivenThereIsAServiceRunningOn(port2, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_200_favouring_forward_slash_route_because_it_is_first()
    {
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route1 = GivenDefaultRoute(port1);
        var route2 = GivenCatchAllRoute(port2);
        var configuration = GivenServiceFabricConfiguration(route1, route2);
        GivenThereIsAServiceRunningOn(port1, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_200_with_nothing_and_placeholder_only()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenCatchAllRoute(port);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(string.Empty);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_200_with_simple_url()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenDefaultRoute(port);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    [Trait("Bug", "134")] // https://github.com/ThreeMammals/Ocelot/issues/134
    public async Task Should_fix_issue_134()
    {
        var port = PortFinder.GetRandomPort(); //var port2 = PortFinder.GetRandomPort();
        var methods = new string[] { HttpMethods.Options, HttpMethods.Put, HttpMethods.Get, HttpMethods.Post, HttpMethods.Delete };
        var route1 = GivenRoute(port, "/vacancy/", "/api/v1/vacancy")
            .WithMethods(methods);
        var route2 = GivenRoute(port, "/vacancy/{vacancyId}", "/api/v1/vacancy/{vacancyId}")
            .WithMethods(methods);
        route1.LoadBalancerOptions = route2.LoadBalancerOptions = new(nameof(LeastConnection));
        var configuration = GivenServiceFabricConfiguration(route1, route2);
        GivenThereIsAServiceRunningOn(port, "/api/v1/vacancy/1", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/vacancy/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_200_when_path_missing_forward_slash_as_first_char()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/", "/api/products");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/api/products", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_response_200_when_host_has_trailing_slash()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/", "/api/products");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/api/products", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Theory]
    [InlineData("/products")]
    [InlineData("/products/")]
    public async Task Should_return_ok_when_upstream_url_ends_with_forward_slash_but_template_does_not(string url)
    {
        const string downstreamBasePath = "/products";
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, $"{downstreamBasePath}/", downstreamBasePath);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, downstreamBasePath, HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(url);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Theory]
    [Trait("Bug", "649")] // https://github.com/ThreeMammals/Ocelot/issues/649
    [InlineData("/account/authenticate")]
    [InlineData("/account/authenticate/")]
    public async Task Should_fix_issue_649(string url)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/account/authenticate/", "/authenticate");
        var configuration = GivenServiceFabricConfiguration(route);
        configuration.GlobalConfiguration.BaseUrl = DownstreamUrl(port);
        GivenThereIsAServiceRunningOn(port, "/authenticate", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(url);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    public async Task Should_return_not_found_when_upstream_url_ends_with_forward_slash_but_template_does_not()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/products", "/products");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/products", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/products/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [Trait("Bug", "683")] // https://github.com/ThreeMammals/Ocelot/issues/683
    [InlineData("/products/{productId}", "/products/{productId}", "/products/")]
    public async Task Should_return_response_200_with_empty_placeholder(string downstream, string upstream, string requestURL)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstream, downstream);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, requestURL, HttpStatusCode.OK, "Hello from Aly");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestURL);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Aly");
    }

    [Fact]
    public async Task Should_return_response_200_with_complex_url()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/products/{productId}", "/api/products/{productId}");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/api/products/1", HttpStatusCode.OK, "Some Product");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/products/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Some Product");
    }

    [Fact]
    public async Task Should_return_response_200_with_complex_url_that_starts_with_placeholder()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/{variantId}/products/{productId}", "/api/{variantId}/products/{productId}");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/api/23/products/1", HttpStatusCode.OK, "Some Product");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("23/products/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Some Product");
    }

    [Fact]
    public async Task Should_not_add_trailing_slash_to_downstream_url()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/products/{productId}", "/api/products/{productId}");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/api/products/1", HttpStatusCode.OK, "Some Product");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/products/1");
        ThenTheDownstreamUrlPathShouldBe("/api/products/1");
    }

    [Fact]
    public async Task Should_return_response_201_with_simple_url()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenDefaultRoute(port).WithMethods(HttpMethods.Post);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/", HttpStatusCode.Created, string.Empty);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIPostUrlOnTheApiGateway("/", "postContent");
        ThenTheStatusCodeShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Should_return_response_201_with_complex_query_string()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/newThing", "/newThing");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/newThing", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/newThing?DeviceType=IphoneApp&Browser=moonpigIphone&BrowserString=-&CountryCode=123&DeviceName=iPhone 5 (GSM+CDMA)&OperatingSystem=iPhone OS 7.1.2&BrowserVersion=3708AdHoc&ipAddress=-");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Theory]
    [Trait("Feat", "89")] // https://github.com/ThreeMammals/Ocelot/pull/89
    [InlineData("/api/{finalUrlPath}", "/api/api1/{finalUrlPath}", "/api/api1/product/products/categories/", "/api/product/products/categories/")]
    [InlineData("/api/{urlPath}", "/myApp1Name/api/{urlPath}", "/myApp1Name/api/products/1", "/api/products/1")]
    public async Task Should_return_response_200_with_placeholder_for_final_url_path2(string downstreamPathTemplate, string upstreamPathTemplate, string requestURL, string downstreamPath)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstreamPathTemplate, downstreamPathTemplate);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, downstreamPath, HttpStatusCode.OK, "Some Product");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestURL);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Some Product");
    }

    [Theory]
    [Trait("Bug", "748")] // https://github.com/ThreeMammals/Ocelot/issues/748
    [InlineData("/downstream/test/{everything}", "/upstream/test/{everything}", "/upstream/test/1", "/downstream/test/1", "?p1=v1&p2=v2&something-else=")]
    [InlineData("/downstream/test/{everything}", "/upstream/test/{everything}", "/upstream/test/", "/downstream/test/", "?p1=v1&p2=v2&something-else=")]
    [InlineData("/downstream/test/{everything}", "/upstream/test/{everything}", "/upstream/test", "/downstream/test", "?p1=v1&p2=v2&something-else=")]
    [InlineData("/downstream/test/{everything}", "/upstream/test/{everything}", "/upstream/test123", null, null)]
    [InlineData("/downstream/{version}/test/{everything}", "/upstream/{version}/test/{everything}", "/upstream/v1/test/123", "/downstream/v1/test/123", "?p1=v1&p2=v2&something-else=")]
    [InlineData("/downstream/{version}/test", "/upstream/{version}/test", "/upstream/v1/test", "/downstream/v1/test", "?p1=v1&p2=v2&something-else=")]
    [InlineData("/downstream/{version}/test", "/upstream/{version}/test", "/upstream/test", null, null)]
    public async Task Should_return_correct_downstream_when_omitting_ending_placeholder(string downstreamPathTemplate, string upstreamPathTemplate, string requestURL, string downstreamURL, string queryString)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstreamPathTemplate, downstreamPathTemplate);
        var configuration = GivenServiceFabricConfiguration(route);

        GivenThereIsAServiceRunningOn(port, "/", HttpStatusCode.OK, "Hello from Aly");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestURL);
        ThenTheDownstreamUrlPathShouldBe(downstreamURL);

        // Now check the same URL but with query string
        // Catch-All placeholder should forward any path + query string combinations to the downstream service
        // More: https://ocelot.readthedocs.io/en/latest/features/routing.html#placeholders:~:text=This%20will%20forward%20any%20path%20%2B%20query%20string%20combinations%20to%20the%20downstream%20service%20after%20the%20path%20%2Fapi.
        await WhenIGetUrlOnTheApiGateway(requestURL + queryString);
        ThenTheDownstreamUrlPathShouldBe(downstreamURL);
        ThenTheDownstreamUrlQueryStringShouldBe(queryString);
    }

    [Trait("PR", "1911")] // https://github.com/ThreeMammals/Ocelot/pull/1911
    [Trait("Docs", "https://ocelot.readthedocs.io/en/latest/features/routing.html#catch-all-query-string")]
    [Theory(DisplayName = "Catch All Query String should be forwarded with all query string parameters with(out) last slash")]
    [InlineData("/apipath/contracts?{everything}", "/contracts?{everything}", "/contracts", "/apipath/contracts", "")]
    [InlineData("/apipath/contracts?{everything}", "/contracts?{everything}", "/contracts?", "/apipath/contracts", "")]
    [InlineData("/apipath/contracts?{everything}", "/contracts?{everything}", "/contracts?p1=v1&p2=v2", "/apipath/contracts", "?p1=v1&p2=v2")]
    [InlineData("/apipath/contracts/?{everything}", "/contracts/?{everything}", "/contracts/?", "/apipath/contracts/", "")]
    [InlineData("/apipath/contracts/?{everything}", "/contracts/?{everything}", "/contracts/?p3=v3&p4=v4", "/apipath/contracts/", "?p3=v3&p4=v4")]
    [InlineData("/apipath/contracts?{everything}", "/contracts?{everything}", "/contracts?filter=(-something+123+else)", "/apipath/contracts", "?filter=(-something%20123%20else)")]
    public async Task Should_forward_Catch_All_query_string_when_last_slash(string downstream, string upstream, string requestURL, string downstreamPath, string queryString)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstream, downstream);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, downstreamPath, HttpStatusCode.OK, "Hello from Raman");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestURL);
        ThenTheDownstreamUrlPathShouldBe(downstreamPath); // !
        ThenTheDownstreamUrlQueryStringShouldBe(queryString); // !!
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Raman");
    }

    [Theory]
    [Trait("Bug", "2199")] // https://github.com/ThreeMammals/Ocelot/issues/2199
    [Trait("Feat", "2200")] // https://github.com/ThreeMammals/Ocelot/pull/2200
    [InlineData("/api/invoices/{url0}-{url1}-{url2}", "/api/invoices_{url0}/{url1}-{url2}_abcd/{url3}?urlId={url4}",
        "/api/invoices_abc/def-ghi_abcd/xyz?urlId=bla", "/api/invoices/abc-def-ghi", "?urlId=bla")]
    [InlineData("/api/products/{category}-{subcategory}/{filter}", "/api/products_{category}/{subcategory}_details/{itemId}?filter={filter}",
        "/api/products_electronics/computers_details/123?filter=active", "/api/products/electronics-computers/active", "")]
    [InlineData("/api/users/{userId}/posts/{postId}/{lang}", "/api/users/{userId}/{postId}_content/{timestamp}?lang={lang}",
        "/api/users/101/2022_content/2024?lang=en", "/api/users/101/posts/2022/en", "")]
    [InlineData("/api/categories/{cat}-{subcat}?sort={sort}", "/api/categories_{cat}/{subcat}_items/{itemId}?sort={sort}",
        "/api/categories_home/furniture_items/789?sort=asc", "/api/categories/home-furniture", "?sort=asc")]
    [InlineData("/api/orders/{order}-{detail}?status={status}", "/api/orders_{order}/{detail}_invoice/{ref}?status={status}",
        "/api/orders_987/abc_invoice/123?status=shipped", "/api/orders/987-abc", "?status=shipped")]
    [InlineData("/api/transactions/{type}-{region}", "/api/transactions_{type}/{region}_summary/{year}?q={query}",
        "/api/transactions_sales/NA_summary/2024?q=forecast", "/api/transactions/sales-NA", "?q=forecast")]
    [InlineData("/api/resources/{resource}-{subresource}", "/api/resources_{resource}/{subresource}_data/{id}?key={apikey}",
        "/api/resources_images/photos_data/555?key=xyz123", "/api/resources/images-photos", "?key=xyz123")]
    [InlineData("/api/accounts/{account}-{detail}", "/api/accounts_{account}/{detail}_info/{id}?opt={option}",
        "/api/accounts_admin/settings_info/101?opt=true", "/api/accounts/admin-settings", "?opt=true")]
    public async Task ShouldMatchComplexQueriesWithEmbeddedPlaceholders(string downstream, string upstream, string requestUrl, string downstreamPath, string queryString)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstream, downstream);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, downstreamPath, HttpStatusCode.OK, "Hello from Guillaume");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestUrl);
        ThenTheDownstreamUrlPathShouldBe(downstreamPath);
        ThenTheDownstreamUrlQueryStringShouldBe(queryString);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Guillaume");
    }
    
    [Theory]
    [Trait("Bug", "2209")] // https://github.com/ThreeMammals/Ocelot/issues/2209
    [InlineData("/api/invoices/{url0}-{url1}-{url2}", "/api/invoices_{url0}/{url1}-{url2}_abcd/{url3}?urlId={url4}", 
        "/api/InvoIces_abc/def-ghi_abcd/xyz?urlId=bla", "/api/invoices/abc-def-ghi", "?urlId=bla")]
    [InlineData("/api/products/{category}-{subcategory}/{filter}", "/api/products_{category}/{subcategory}_details/{itemId}?filter={filter}", 
        "/API/PRODUCTS_electronics/computers_details/123?filter=active", "/api/products/electronics-computers/active", "")]
    [InlineData("/api/users/{userId}/posts/{postId}/{lang}", "/api/users/{userId}/{postId}_content/{timestamp}?lang={lang}", 
        "/api/UsErS/101/2022_content/2024?lang=en", "/api/users/101/posts/2022/en", "")]
    [InlineData("/api/categories/{cat}-{subcat}?sort={sort}", "/api/categories_{cat}/{subcat}_items/{itemId}?sort={sort}", 
        "/api/CATEGORIES_home/furniture_items/789?sort=asc", "/api/categories/home-furniture", "?sort=asc")]
    [InlineData("/api/orders/{order}-{detail}?status={status}", "/api/orders_{order}/{detail}_invoice/{ref}?status={status}", 
        "/API/ORDERS_987/abc_invOiCE/123?status=shipped", "/api/orders/987-abc", "?status=shipped")]
    [InlineData("/api/transactions/{type}-{region}", "/api/transactions_{type}/{region}_summary/{year}?q={query}", 
        "/api/TRanSacTIONS_sales/NA_summary/2024?q=forecast", "/api/transactions/sales-NA", "?q=forecast")]
    public async Task ShouldMatchComplexQueriesCaseInsensitive(string downstream, string upstream, string requestUrl, string downstreamPath, string queryString)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstream, downstream);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, downstreamPath, HttpStatusCode.OK, "Hello from Guillaume");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestUrl);
        ThenTheDownstreamUrlPathShouldBe(downstreamPath);
        ThenTheDownstreamUrlQueryStringShouldBe(queryString);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Guillaume");
    }
    
    [Theory]
    [Trait("Bug", "2209")] // https://github.com/ThreeMammals/Ocelot/issues/2209
    [InlineData("/api/invoices/{url0}-{url1}-{url2}", "/api/invoices_{url0}/{url1}-{url2}_abcd/{url3}?urlId={url4}", 
        "/api/InvoIces_abc/def-ghi_abcd/xyz?urlId=bla", "/api/invoices/abc-def-ghi")]
    [InlineData("/api/products/{category}-{subcategory}/{filter}", "/api/products_{category}/{subcategory}_details/{itemId}?filter={filter}", 
        "/API/PRODUCTS_electronics/computers_details/123?filter=active", "/api/products/electronics-computers/active")]
    [InlineData("/api/users/{userId}/posts/{postId}/{lang}", "/api/users/{userId}/{postId}_content/{timestamp}?lang={lang}", 
        "/api/UsErS/101/2022_content/2024?lang=en", "/api/users/101/posts/2022/en")]
    [InlineData("/api/categories/{cat}-{subcat}?sort={sort}", "/api/categories_{cat}/{subcat}_items/{itemId}?sort={sort}", 
        "/api/CATEGORIES_home/furniture_items/789?sort=asc", "/api/categories/home-furniture")]
    [InlineData("/api/orders/{order}-{detail}?status={status}", "/api/orders_{order}/{detail}_invoice/{ref}?status={status}", 
        "/API/ORDERS_987/abc_invOiCE/123?status=shipped", "/api/orders/987-abc")]
    [InlineData("/api/transactions/{type}-{region}", "/api/transactions_{type}/{region}_summary/{year}?q={query}", 
        "/api/TRanSacTIONS_sales/NA_summary/2024?q=forecast", "/api/transactions/sales-NA")]
    public async Task ShouldNotMatchComplexQueriesCaseSensitive(string downstream, string upstream, string requestUrl, string downstreamPath)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstream, downstream);
        route.RouteIsCaseSensitive = true;
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, downstreamPath, HttpStatusCode.OK, "Hello from Guillaume");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestUrl);
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [Trait("Bug", "2212")] // https://github.com/ThreeMammals/Ocelot/issues/2212
    [InlineData("/data-registers/{version}/it/{everything}", "/dati-registri/{version}/{everything}", "/dati-registri/v1.0/operatore/R80QQ5J9600/valida", "/data-registers/v1.0/it/operatore/R80QQ5J9600/valida")]
    [InlineData("/files/{version}/uploads/{everything}", "/data/{version}/storage/{everything}", "/data/v2.0/storage/images/photos/nature", "/files/v2.0/uploads/images/photos/nature")]
    [InlineData("/resources/{area}/details/{everything}", "/api/resources/{area}/info/{everything}", "/api/resources/global/info/stats/2024/data", "/resources/global/details/stats/2024/data")]
    [InlineData("/users/{userId}/logs/{everything}", "/data/users/{userId}/activity/{everything}", "/data/users/12345/activity/session/login/2024", "/users/12345/logs/session/login/2024")]
    [InlineData("/orders/{orderId}/items/{everything}", "/ecommerce/{orderId}/details/{everything}", "/ecommerce/98765/details/category/electronics/phone", "/orders/98765/items/category/electronics/phone")]
    [InlineData("/tasks/{taskId}/subtasks/{everything}", "/work/{taskId}/breakdown/{everything}", "/work/56789/breakdown/phase/3/step/2", "/tasks/56789/subtasks/phase/3/step/2")]
    [InlineData("/configs/{env}/overrides/{everything}", "/settings/{env}/{everything}", "/settings/prod/feature/toggles", "/configs/prod/overrides/feature/toggles")]
    public async Task OnlyTheLastPlaceholderShouldMatchSeveralSegments(string downstream, string upstream, string requestUrl, string downstreamPath)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstream, downstream);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, downstreamPath, HttpStatusCode.OK, "Hello from Guillaume");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestUrl);
        ThenTheDownstreamUrlPathShouldBe(downstreamPath);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Guillaume");
    }

    [Fact]
    [Trait("Feat", "91")] // https://github.com/ThreeMammals/Ocelot/issues/91
    [Trait("Feat", "94")] // https://github.com/ThreeMammals/Ocelot/pull/94
    public async Task Should_return_response_201_with_simple_url_and_multiple_upstream_http_method()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRouteWithMethods(port, HttpMethods.Get, HttpMethods.Post);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/", HttpStatusCode.Created, nameof(HttpStatusCode.Created));
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIPostUrlOnTheApiGateway("/", "postContent");
        ThenTheStatusCodeShouldBe(HttpStatusCode.Created);
        await ThenTheResponseBodyShouldBeAsync(nameof(HttpStatusCode.Created));
    }

    [Fact]
    [Trait("Feat", "91")] // https://github.com/ThreeMammals/Ocelot/issues/91
    [Trait("Feat", "94")] // https://github.com/ThreeMammals/Ocelot/pull/94
    public async Task Should_return_response_200_with_simple_url_and_any_upstream_http_method()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenDefaultRoute(port);
        route.UpstreamHttpMethod.Clear(); // any http method
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    [Trait("Bug", "134")] // https://github.com/ThreeMammals/Ocelot/issues/134
    public async Task Should_return_404_when_calling_upstream_route_with_no_matching_downstream_route()
    {
        var port = PortFinder.GetRandomPort();
        var methods = new string[] { HttpMethods.Options, HttpMethods.Put, HttpMethods.Get, HttpMethods.Post, HttpMethods.Delete };
        var route1 = GivenRoute(port, "/vacancy/", "/api/v1/vacancy").WithMethods(methods);
        var route2 = GivenRoute(port, "/vacancy/{vacancyId}", "/api/v1/vacancy/{vacancyId}").WithMethods(methods);
        route1.LoadBalancerOptions = route2.LoadBalancerOptions = new(nameof(LeastConnection));
        var configuration = GivenServiceFabricConfiguration(route1, route2);
        GivenThereIsAServiceRunningOn(port, "/api/v1/vacancy/1", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("api/vacancy/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait("Bug", "145")] // https://github.com/ThreeMammals/Ocelot/issues/145
    public async Task Should_not_set_trailing_slash_on_url_template()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/platform/{url}", "/api/{url}");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/api/swagger/lib/backbone-min.js", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/platform/swagger/lib/backbone-min.js");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
        ThenTheDownstreamUrlPathShouldBe("/api/swagger/lib/backbone-min.js");
    }

    [Fact]
    [Trait("Feat", "270")] // https://github.com/ThreeMammals/Ocelot/issues/270
    [Trait("PR", "272")] // https://github.com/ThreeMammals/Ocelot/pull/272
    public async Task Should_use_priority()
    {
        var port1 = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route1 = GivenRoute(port1, "/goods/{url}", "/goods/{url}")
            .WithPriority(0);
        var route2 = GivenRoute(port2, "/goods/delete", "/goods/delete");
        var configuration = GivenServiceFabricConfiguration(route1, route2);
        GivenThereIsAServiceRunningOn(port2, "/goods/delete", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/goods/delete");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    [Trait("Bug", "548")] // https://github.com/ThreeMammals/Ocelot/issues/548
    public async Task Should_match_multiple_paths_with_catch_all()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenCatchAllRoute(port);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/test/toot", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/test/toot");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Fact]
    [Trait("Bug", "271")] // https://github.com/ThreeMammals/Ocelot/issues/271
    public async Task Should_fix_issue_271()
    {
        var port = PortFinder.GetRandomPort();
        var port2 = PortFinder.GetRandomPort();
        var route1 = GivenRoute(port, "/api/v1/{everything}", "/api/v1/{everything}")
            .WithMethods(HttpMethods.Get, HttpMethods.Put, HttpMethods.Post);
        var route2 = GivenRoute(port2, "/connect/token", "/connect/token")
            .WithMethods(HttpMethods.Post);
        var configuration = GivenServiceFabricConfiguration(route1, route2);
        GivenThereIsAServiceRunningOn(port, "/api/v1/modules/Test", HttpStatusCode.OK, "Hello from Laura");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/api/v1/modules/Test");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Laura");
    }

    [Theory]
    [Trait("Bug", "2116")] // https://github.com/ThreeMammals/Ocelot/issues/2116
    [InlineData("debug()")] // no query
    [InlineData("debug%28%29")] // debug()
    public async Task Should_change_downstream_path_by_upstream_path_when_path_contains_malicious_characters(string path)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/api/{path}", "/routed/api/{path}");
        var configuration = GivenServiceFabricConfiguration(route);
        var decodedDownstreamUrlPath = $"/routed/api/{HttpUtility.UrlDecode(path)}";
        GivenThereIsAServiceRunningOn(port, decodedDownstreamUrlPath, HttpStatusCode.OK, string.Empty);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway($"/api/{path}"); // should be encoded
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheDownstreamUrlPathShouldBe(decodedDownstreamUrlPath);
    }

    [Fact]
    [Trait("Bug", "2064")] // https://github.com/ThreeMammals/Ocelot/issues/2064
    [Trait("Bug", "2065")] // https://github.com/ThreeMammals/Ocelot/discussions/2065
    public async Task Should_match_correct_route_when_placeholder_appears_after_query_start()
    {
        const string DownstreamPath = "/1/products/1";
        var port = PortFinder.GetRandomPort();
        var configuration = GivenServiceFabricConfiguration(
            GivenRoute(port, "/{tenantId}/products?{everything}", "/{tenantId}/products?{everything}"), // This route should NOT BE matched
            GivenRoute(port, "/{tenantId}/products/{everything}", "/{tenantId}/products/{everything}")); // This route should BE matched
        GivenThereIsAServiceRunningOn(port, DownstreamPath, HttpStatusCode.OK, "Hello from Finn");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/1/products/1");
        ThenTheDownstreamUrlPathShouldBe(DownstreamPath);
        ThenTheDownstreamUrlQueryStringShouldBe(string.Empty);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Finn");
    }

    [Fact]
    [Trait("Bug", "2132")] // https://github.com/ThreeMammals/Ocelot/issues/2132
    public async Task Should_match_correct_route_when_a_configuration_exists_with_query_param_wildcard()
    {
        const string DownstreamPath = "/api/v1/apple";
        var port = PortFinder.GetRandomPort();
        var configuration = GivenServiceFabricConfiguration(
            GivenRoute(port, "/api/v1/abc?{everything}", "/api/v1/abc?{everything}"), // This route should NOT be matched
            GivenRoute(port, "/api/v1/abc2/{everything}", "/api/v1/{everything}")); // This route should be matched
        GivenThereIsAServiceRunningOn(port, DownstreamPath, HttpStatusCode.OK, "Hello from Finn");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/api/v1/abc2/apple?isRequired=1");
        ThenTheDownstreamUrlPathShouldBe(DownstreamPath);
        ThenTheDownstreamUrlQueryStringShouldBe("?isRequired=1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        await ThenTheResponseBodyShouldBeAsync("Hello from Finn");
    }

    [Fact]
    [Trait("Bug", "2428")] // https://github.com/ThreeMammals/Ocelot/issues/2428
    [Trait("PR", "2429")] // https://github.com/ThreeMammals/Ocelot/pull/2429
    public async Task Should_replace_placeholders_with_values_of_each_request()
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, "/products/{productId}", "/api/products/{productId}");
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, "/", MapDownstreamPath);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway("/products/1");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheDownstreamUrlPathShouldBe("/api/products/1");
        await WhenIGetUrlOnTheApiGateway("/products/2");
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheDownstreamUrlPathShouldBe("/api/products/2");
    }

    [Theory]
    [InlineData("/v3/Orders/$query", "/v1/Orders/$query",
                "/v3/Orders/$query", "/v1/Orders/$query")]
    [InlineData("/v3/Orders/$query", "/v1/Orders/$query",
                "/v3/Orders/%24query", "/v1/Orders/$query")]
    [InlineData("/api/{id}/$count", "/api/{id}/$count",
                "/api/5/$count", "/api/5/$count")]
    [InlineData("/odata/Products(1)", "/odata/Products(1)",
                "/odata/Products(1)", "/odata/Products(1)")]
    [InlineData("/odata/Products(1)", "/odata/Products(1)",
                "/odata/Products%281%29", "/odata/Products(1)")]
    [InlineData("/odata/Products({key})/Name", "/api/products/{key}/name",
                "/odata/Products(1)/Name", "/api/products/1/name")]
    [Trait("Bug", "2143")] // https://github.com/ThreeMammals/Ocelot/issues/2143
    [Trait("PR", "2430")] // https://github.com/ThreeMammals/Ocelot/pull/2430
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_match_route_when_upstream_path_template_contains_special_characters(
        string upstreamPath, string downstreamPath, string requestUrl, string expectedDownstreamPath)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstreamPath, downstreamPath);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, expectedDownstreamPath, HttpStatusCode.OK, "Hello from Beka");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestUrl);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheDownstreamUrlPathShouldBe(expectedDownstreamPath);
        await ThenTheResponseBodyShouldBeAsync("Hello from Beka");
    }

    [Theory]
    [InlineData("/api/v1.0/items", "/api/v1X0/items")]
    [InlineData("/files/.well-known", "/files")]
    [InlineData("/api/items|admin", "/api/admin")]
    [InlineData("/odata/Orders?$top={top}", "/odata/Orders?top=5")]
    [InlineData("/api/v1.0/items?id={id}", "/api/v1X0/items?id=1")]
    [Trait("Bug", "2143")] // https://github.com/ThreeMammals/Ocelot/issues/2143
    [Trait("PR", "2430")] // https://github.com/ThreeMammals/Ocelot/pull/2430
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_not_match_route_when_path_differs_from_upstream_path_template_by_special_characters(
        string upstreamPath, string requestUrl)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstreamPath, upstreamPath);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOnPath(port, upstreamPath);
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestUrl);
        ThenTheStatusCodeShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("/odata/Orders?$top={top}", "/api/orders?top={top}",
                "/odata/Orders?$top=5", "/api/orders", "?top=5&$top=5")]
    [InlineData("/odata/Orders/?$top={top}", "/api/orders?top={top}",
                "/odata/Orders/?$top=5", "/api/orders", "?top=5&$top=5")]
    [InlineData("/odata/Orders?$top={top}", "/api/orders?top={top}",
                "/odata/Orders?$top=5&$skip=10", "/api/orders", "?top=5&$top=5&$skip=10")]
    [InlineData("/odata/Products({key})?$select={fields}", "/api/products/{key}?fields={fields}",
                "/odata/Products(1)?$select=Name", "/api/products/1", "?fields=Name&$select=Name")]
    [InlineData("/api/v1.0/items?id={id}", "/api/items/{id}",
                "/api/v1.0/items?id=1", "/api/items/1", "")]
    [Trait("Bug", "2143")] // https://github.com/ThreeMammals/Ocelot/issues/2143
    [Trait("PR", "2430")] // https://github.com/ThreeMammals/Ocelot/pull/2430
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_match_route_when_upstream_path_template_contains_special_characters_and_query_string(
        string upstreamPath, string downstreamPath, string requestUrl, string expectedDownstreamPath, string expectedQueryString)
    {
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, upstreamPath, downstreamPath);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, expectedDownstreamPath, HttpStatusCode.OK, "Hello from Beka");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);
        await WhenIGetUrlOnTheApiGateway(requestUrl);
        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheDownstreamUrlPathShouldBe(expectedDownstreamPath);
        ThenTheDownstreamUrlQueryStringShouldBe(expectedQueryString);
        await ThenTheResponseBodyShouldBeAsync("Hello from Beka");
    }

    /// <summary>
    /// OData v4.02 Part 2 URL Conventions, section 4 Resource Path.
    /// URL examples without query strings are routed end to end.
    /// </summary>
    /// <remarks>
    /// Docs: <see href="https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ResourcePath">OData Version 4.02. Part 2: URL Conventions | 4 Resource Path</see>.
    /// </remarks>
    [Theory(DisplayName = "Route OData v4.02 Resource Path specification examples without query strings")]
    [InlineData("/$metadata")] // Example 5 -> Addressing the Model for a Service -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheModelforaService
    [InlineData("/$batch")] // Example 7 -> Addressing the Batch Endpoint for a Service -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheBatchEndpointforaService
    [InlineData("/Products")] // Example 8 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/ProductsByCategoryId(categoryId=2)")] // Example 9 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/BestProductEverCreated")] // Example 11 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/Categories(1)")] // Example 12 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/Categories(1)/Children/myNs.Product(7)")] // Example 13 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/Products/Model.MostExpensive()")] // Example 14 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/Products(1)/Supplier")] // Example 15 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/Products(1)/Model.MostRecentOrder()")] // Example 16 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/Categories(1)/Products")] // Example 17 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/Categories(1)/Model.TopTenProducts()")] // Example 18 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/Categories(1)/Products/Model.AllOrders()")] // Example 19 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/Categories(ID=1)/Products(ID=1)")] // Example 20 -> Canonical URL -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#CanonicalURL
    [InlineData("/Products(1)")] // Example 21 -> Canonical URL -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#CanonicalURL
    [InlineData("/Company")] // Example 22 -> Canonical URL -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#CanonicalURL
    [InlineData("/Orders(1)/Items(OrderID=1,ItemNo=2)")] // Example 23 -> URLs for Related Entities with Referential Constraints -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#URLsforRelatedEntitieswithReferentialConstraints
    [InlineData("/Orders(1)/Items(2)")] // Example 24 -> URLs for Related Entities with Referential Constraints -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#URLsforRelatedEntitieswithReferentialConstraints
    [InlineData("/Employees(SSN='123-45-6789')")] // Example 26 -> Alternate Keys -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AlternateKeys
    [InlineData("/Employees(ID='A1245')")] // Example 26 -> Alternate Keys -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AlternateKeys
    [InlineData("/Employees('A1245')")] // Example 26 -> Alternate Keys -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AlternateKeys
    [InlineData("/Employees/A1245")] // Example 27 -> Key-as-Segment Convention -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#KeyasSegmentConvention
    [InlineData("/People/O'Neil")] // Example 27 -> Key-as-Segment Convention -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#KeyasSegmentConvention
    [InlineData("/People/O%27Neil")] // Example 27 -> Key-as-Segment Convention -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#KeyasSegmentConvention
    [InlineData("/Categories/Smartphone%2FTablet")] // Example 27 -> Key-as-Segment Convention -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#KeyasSegmentConvention
    [InlineData("/ThingyWithDurationKey/P12DT23H59M59.999999999999S")] // Example 27 -> Key-as-Segment Convention -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#KeyasSegmentConvention
    [InlineData("/ThingyWithEnumerationKey/Yellow")] // Example 27 -> Key-as-Segment Convention -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#KeyasSegmentConvention
    [InlineData("/OrderItems(OrderID=1,ItemNo=2)")] // Example 28 -> Key-as-Segment Convention -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#KeyasSegmentConvention
    [InlineData("/OrderItems/1/2")] // Example 28 -> Key-as-Segment Convention -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#KeyasSegmentConvention
    [InlineData("/Orders/1/Items/2")] // Example 29 -> Key-as-Segment Convention -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#KeyasSegmentConvention
    [InlineData("/Categories(1)/Products/$ref")] // Example 30 -> Addressing References between Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingReferencesbetweenEntities
    [InlineData("/Categories(1)/Products(0)/$ref")] // Example 31 -> Addressing References between Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingReferencesbetweenEntities
    [InlineData("/Products(0)/Category/$ref")] // Example 31 -> Addressing References between Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingReferencesbetweenEntities
    [InlineData("/Categories(1)/Products/$count")] // Example 33 -> Addressing the Count of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCountofaCollection
    [InlineData("/Products/$count")] // Example 34 -> Addressing the Count of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCountofaCollection
    [InlineData("/MainSupplier/Addresses/0")] // Example 38 -> Addressing a Member of an Ordered Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingaMemberofanOrderedCollection
    [InlineData("/Customers/Model.VipCustomer")] // Example 39 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Customers/Model.VipCustomer(1)")] // Example 40 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Customers(1)/Model.VipCustomer")] // Example 40 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Customers(1)/Address/Model.DetailedAddress/Location")] // Example 41 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Pictures('Sunset4321299432')/$value")] // Example 48 -> Addressing the Media Stream of a Media Entity -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheMediaStreamofaMediaEntity
    [Trait("Bug", "2143")] // https://github.com/ThreeMammals/Ocelot/issues/2143
    [Trait("PR", "2430")] // https://github.com/ThreeMammals/Ocelot/pull/2430
    [Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
    public async Task Should_route_OData_v4_02_ResourcePath_spec_examples_without_query_strings(string resourcePath)
    {
        // ASP.NET decodes escaped characters such as %27, but preserves escaped slashes (%2F) in Request.Path
        var path = resourcePath.Contains("%2F", StringComparison.OrdinalIgnoreCase)
            ? resourcePath
            : Uri.UnescapeDataString(resourcePath);
        var port = PortFinder.GetRandomPort();
        var route = GivenRoute(port, path, path);
        var configuration = GivenServiceFabricConfiguration(route);
        GivenThereIsAServiceRunningOn(port, path, HttpStatusCode.OK, "Hello from OData");
        GivenThereIsAConfiguration(configuration);
        GivenOcelotIsRunning(WithServiceFabric);

        await WhenIGetUrlOnTheApiGateway(resourcePath);

        ThenTheStatusCodeShouldBe(HttpStatusCode.OK);
        ThenTheDownstreamUrlPathShouldBe(path);
        await ThenTheResponseBodyShouldBeAsync("Hello from OData");
    }

    private void GivenThereIsAServiceRunningOn(int port, string basePath, HttpStatusCode statusCode, string responseBody)
    {
        handler.GivenThereIsAServiceRunningOn(port, basePath, MapStatusCode);

        Task MapStatusCode(HttpContext context)
        {
            _downstreamPath = !string.IsNullOrEmpty(context.Request.PathBase.Value)
                ? context.Request.PathBase.Value + context.Request.Path.Value
                : context.Request.Path.Value;
            _downstreamQuery = context.Request.QueryString.HasValue ? context.Request.QueryString.Value : string.Empty;
            bool oK = _downstreamPath == basePath;
            context.Response.StatusCode = oK ? (int)statusCode : (int)HttpStatusCode.NotFound;
            return context.Response.WriteAsync(oK ? responseBody : "Downstream path didn't match base path");
        }
    }

    private Task MapDownstreamPath(HttpContext context)
    {
        _downstreamPath = context.Request.Path.Value;
        return context.Response.WriteAsync(_downstreamPath);
    }

    private void ThenTheDownstreamUrlPathShouldBe(string expectedDownstreamPath)
    {
        _downstreamPath.ShouldBe(expectedDownstreamPath);
    }

    private void ThenTheDownstreamUrlQueryStringShouldBe(string expectedQueryString)
    {
        _downstreamQuery.ShouldBe(expectedQueryString);
    }
}

