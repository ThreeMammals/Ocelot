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

    /// <summary>
    /// OData v4.02 Part 2 URL Conventions, section 5 Query Options.
    /// Every full-URL query-options example in the specification is expected to route
    /// and forward its query string unchanged after standard URI normalization.
    /// </summary>
    [Theory(DisplayName = "Route OData v4.02 Query Options specification examples")]
    [InlineData("/People?$filter=Age gt '50'")]
    [InlineData("/Products?$filter=Name eq 'Milk'")]
    [InlineData("/Products?$filter=Name ne 'Milk'")]
    [InlineData("/Products?$filter=Name gt 'Milk'")]
    [InlineData("/Products?$filter=Name ge 'Milk'")]
    [InlineData("/Products?$filter=Name lt 'Milk'")]
    [InlineData("/Products?$filter=Name le 'Milk'")]
    [InlineData("/Products?$filter=Name eq 'Milk' and Price lt 2.55")]
    [InlineData("/Products?$filter=Name eq 'Milk' or Price lt 2.55")]
    [InlineData("/Products?$filter=not endswith(Name,'ilk')")]
    [InlineData("/Products?$filter=style has Sales.Pattern'Yellow'")]
    [InlineData("/Products?$filter=Name in ('Milk', 'Cheese')")]
    [InlineData("/Products?$filter=Price add 2.45 eq 5.00")]
    [InlineData("/Products?$filter=Price sub 0.55 eq 2.00")]
    [InlineData("/Products?$filter=Price mul 2.0 eq 5.10")]
    [InlineData("/Products?$filter=Price div 2.55 eq 1")]
    [InlineData("/Products?$filter=Rating div 2 eq 2")]
    [InlineData("/Products?$filter=Rating divby 2 eq 2.5")]
    [InlineData("/Products?$filter=Rating mod 5 eq 0")]
    [InlineData("/Products?$filter=(4 add 5) mod (4 sub 1) eq 0")]
    [InlineData("/Customers?$filter=concat(concat(City,', '),Country) eq 'Berlin, Germany'")]
    [InlineData("/Customers?$filter=contains(CompanyName,'Alfreds')")]
    [InlineData("/Customers?$filter=endswith(CompanyName,'Futterkiste')")]
    [InlineData("/Customers?$filter=indexof(CompanyName,'lfreds') eq 1")]
    [InlineData("/Customers?$filter=length(CompanyName) eq 19")]
    [InlineData("/Customers?$filter=startswith(CompanyName,'Alfr')")]
    [InlineData("/Customers?$filter=substring(CompanyName,1) eq 'lfreds Futterkiste'")]
    [InlineData("/Customers?$filter=substring(CompanyName,1,2) eq 'lf'")]
    [InlineData("/Customers?$filter=matchespattern(CompanyName,'%5EA.*e$')")]
    [InlineData("/Customers?$filter=matchespattern(FormattedAddress,'berg$','m')")]
    [InlineData("/Customers?$filter=tolower(CompanyName) eq 'alfreds futterkiste'")]
    [InlineData("/Customers?$filter=toupper(CompanyName) eq 'ALFREDS FUTTERKISTE'")]
    [InlineData("/Customers?$filter=trim(CompanyName) eq CompanyName")]
    [InlineData("/Employees?$filter=day(BirthDate) eq 8")]
    [InlineData("/Employees?$filter=[fractionalseconds(BirthDate) lt 0.1")]
    [InlineData("/Employees?$filter=hour(BirthDate) eq 4")]
    [InlineData("/Employees?$filter=minute(BirthDate) eq 40")]
    [InlineData("/Employees?$filter=month(BirthDate) eq 5")]
    [InlineData("/Employees?$filter=second(BirthDate) eq 40")]
    [InlineData("/Employees?$filter=year(BirthDate) eq 1971")]
    [InlineData("/Orders?$filter=ceiling(Freight) eq 32")]
    [InlineData("/Orders?$filter=floor(Freight) eq 32")]
    [InlineData("/Orders?$filter=round(Freight) eq 32")]
    [InlineData("/Orders?$filter=isof(NorthwindModel.BigOrder)")]
    [InlineData("/Orders?$filter=isof($it,NorthwindModel.BigOrder)")]
    [InlineData("/Orders?$filter=isof(Customer,NorthwindModel.VIPCustomer)")]
    [InlineData("/Orders?$filter=Items/any(d:d/Quantity gt 100)")]
    [InlineData("/Customers?$filter=Orders/any(o:o/ShippingAddress ne Address)")]
    [InlineData("/Categories?$expand=Products($filter=OrderItems/any(oi:oi/UnitPrice ne UnitPrice))")]
    [InlineData("/Orders?$filter=Items/all(d:d/Quantity gt 100)")]
    [InlineData("/ProductsByColors(colors=@c)?@c=[\"red\",\"green\"]")]
    [InlineData("/Price(Product=@p)?@p={\"Color\":\"red\"}")]
    [InlineData("/Customers(1)/EmailAddresses?$filter=endswith($it,'.com')")]
    [InlineData("/Customers?$expand=Orders($filter=$it/Address/City eq ShipTo/City)")]
    [InlineData("/Products?$filter=$it/Model.PositiveReviews()/$count ge 10")]
    [InlineData("/Employees?$filter=LastName eq $root/Employees('A1245')/LastName")]
    [InlineData("/ProductsOrderedBy(Customers=@c)?@c=[$root/Customers('ALFKI'),$root/Customers('BLAUS')]")]
    [InlineData("/Employees('A1245')/self.AvgRating(RatedBy=@peers)?@peers=$root/Employees/$filter(Department eq 'D1')")]
    [InlineData("/Customers?$select=EmailAddresses($filter=endswith($this,'.com'))")]
    [InlineData("/Products?$filter=Price/@Measures.Currency eq 'EUR'")]
    [InlineData("/Employees?$filter=@Core.Messages/any(m:m/severity eq 'error')")]
    [InlineData("/Products?$expand=Category")]
    [InlineData("/Customers?$expand=Addresses/Country")]
    [InlineData("/Categories?$expand=Products/$count")]
    [InlineData("/Categories?$expand=Products/$count($search=blue)")]
    [InlineData("/Categories?$expand=Products/$ref")]
    [InlineData("/Categories?$expand=Products/Sales.PremierProduct/$ref")]
    [InlineData("/Categories?$expand=Products/Sales.PremierProduct/$ref($filter=CurrentPromotion eq null)")]
    [InlineData("/Categories?$expand=*/$ref,Supplier")]
    [InlineData("/Employees?$expand=Photo")]
    [InlineData("/Products?$expand=$value")]
    [InlineData("/Categories?$expand=Products($filter=DiscontinuedDate eq null)")]
    [InlineData("/Employees?$expand=ReportsTo($levels=3)")]
    [InlineData("/Categories?$expand=*($levels=2)")]
    [InlineData("/Products?$select=Rating,ReleaseDate")]
    [InlineData("/Products?$select=*")]
    [InlineData("/Products?$select=Name,Description&$expand=Category($select=Name)")]
    [InlineData("/Suppliers?$select=Namespace.PreferredSupplier/AccountRepresentative,Address/Street,Address/Namespace.AddressWithLocation/Location")]
    [InlineData("/Customers?$select=ID,Addresses/$count")]
    [InlineData("/Customers?$select=ID,Addresses/$count($filter=startswith(City,'H'))")]
    [InlineData("/Products?$select=ID,Model.ActionName,Model2.*")]
    [InlineData("/Customers?$select=Address($select=City)")]
    [InlineData("/Customers?$select=Addresses($filter=startswith(City,'H');$top=5;$orderby=Country/Name,City,Street)&$expand=Addresses/Country")]
    [InlineData("/Products?$search=blue OR green")]
    [InlineData("/Orders(10)/Items?$select=Product/Description,Total&$filter=Total gt 100&$orderby=Total&$compute=Product/Price mul Quantity as Total")]
    [InlineData("/Products?debug-mode=true")]
    [InlineData("/Movies?$filter=contains(@word,Title)&@word='Black'")]
    [InlineData("/Movies?$filter=Title eq @title&@title='Wizard of Oz'")]
    [InlineData("/Products/Model.WithIngredients(Ingredients=@i)?@i=[\"Carrots\",\"Ginger\",\"Oranges\"]")]
    [Trait("Bug", "2143")] // https://github.com/ThreeMammals/Ocelot/issues/2143
    [Trait("PR", "2430")] // https://github.com/ThreeMammals/Ocelot/pull/2430
    [Trait("Docs", "https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#QueryOptions")]
    public async Task Should_route_OData_v4_02_QueryOptions_spec_examples(string requestUrl)
    {
        var port = PortFinder.GetRandomPort();
        var queryIndex = requestUrl.IndexOf('?');
        var path = requestUrl[..queryIndex];
        var options = requestUrl[(queryIndex + 1)..].Split('&');
        for (var i = 0; i < options.Length; i++)
        {
            var equalsIndex = options[i].IndexOf('=');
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
