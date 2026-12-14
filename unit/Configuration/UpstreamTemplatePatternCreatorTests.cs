using Ocelot.Cache;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Values;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Ocelot.UnitTests.Configuration;

public class UpstreamTemplatePatternCreatorTests : UnitTest
{
    private readonly Mock<IOcelotCache<Regex>> _cache;
    private readonly UpstreamTemplatePatternCreator _creator;
    private const string MatchEverything = UpstreamTemplatePatternCreator.RegExMatchZeroOrMoreOfEverything;

    public UpstreamTemplatePatternCreatorTests()
    {
        _cache = new();
        _creator = new UpstreamTemplatePatternCreator(_cache.Object);
    }

    [Fact]
    public void Should_match_up_to_next_slash()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/api/v{apiVersion}/cards",
            Priority = 0,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe("^(?i)/api/v[^/]+/cards$");
        result.Priority.ShouldBe(0);
    }

    [Fact]
    public void Should_use_re_route_priority()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/orders/{catchAll}",
            Priority = 0,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe($"^(?i)/orders(?:|/{MatchEverything})$");
        result.Priority.ShouldBe(0);
    }

    [Fact]
    public void Should_use_zero_priority()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/{catchAll}",
            Priority = 1,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe("^/.*");
        result.Priority.ShouldBe(0);
    }

    [Fact]
    public void Should_set_upstream_template_pattern_to_ignore_case_sensitivity()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/PRODUCTS/{productId}",
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe($"^(?i)/PRODUCTS(?:|/{MatchEverything})$");
        result.Priority.ShouldBe(1);
    }

    [Fact]
    public void Should_match_forward_slash_or_no_forward_slash_if_template_end_with_forward_slash()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/PRODUCTS/",
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe("^(?i)/PRODUCTS(/|)$");
        result.Priority.ShouldBe(1);
    }

    [Fact]
    public void Should_set_upstream_template_pattern_to_respect_case_sensitivity()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/PRODUCTS/{productId}",
            RouteIsCaseSensitive = true,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe($"^/PRODUCTS(?:|/{MatchEverything})$");
        result.Priority.ShouldBe(1);
    }

    [Fact]
    public void Should_create_template_pattern_that_matches_anything_to_end_of_string()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/api/products/{productId}",
            RouteIsCaseSensitive = true,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe($"^/api/products(?:|/{MatchEverything})$");
        result.Priority.ShouldBe(1);
    }

    [Fact]
    public void Should_create_template_pattern_that_matches_more_than_one_placeholder()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/api/products/{productId}/variants/{variantId}",
            RouteIsCaseSensitive = true,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe($"^/api/products/[^/]+/variants(?:|/{MatchEverything})$");
        result.Priority.ShouldBe(1);
    }

    [Fact]
    public void Should_create_template_pattern_that_matches_more_than_one_placeholder_with_trailing_slash()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/api/products/{productId}/variants/{variantId}/",
            RouteIsCaseSensitive = true,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe("^/api/products/[^/]+/variants/[^/]+(/|)$");
        result.Priority.ShouldBe(1);
    }

    [Fact]
    public void Should_create_template_pattern_that_matches_to_end_of_string()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/",
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe("^/$");
        result.Priority.ShouldBe(1);
    }

    [Fact]
    public void Should_create_template_pattern_that_matches_to_end_of_string_when_slash_and_placeholder()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/{url}",
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe("^/.*");
        result.Priority.ShouldBe(0);
    }

    [Fact]
    public void Should_create_template_pattern_that_starts_with_placeholder_then_has_another_later()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/{productId}/products/variants/{variantId}/",
            RouteIsCaseSensitive = true,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe("^/[^/]+/products/variants/[^/]+(/|)$");
        result.Priority.ShouldBe(1);
    }

    [Fact]
    public void Should_create_template_pattern_that_matches_query_string()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/api/subscriptions/{subscriptionId}/updates?unitId={unitId}",
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe($@"^(?i)/api/subscriptions/[^/]+/updates(/$|/\?|\?|$)unitId={MatchEverything}$");
        result.Priority.ShouldBe(1);
    }

    [Fact]
    public void Should_create_template_pattern_that_matches_query_string_with_multiple_params()
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = "/api/subscriptions/{subscriptionId}/updates?unitId={unitId}&productId={productId}",
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.Template.ShouldBe($"^(?i)/api/subscriptions/[^/]+/updates(/$|/\\?|\\?|$)unitId={MatchEverything}&productId={MatchEverything}$");
        result.Priority.ShouldBe(1);
    }

    [Theory]
    [Trait("Bug", "2064")]
    [InlineData("/{tenantId}/products?{everything}", "/1/products/1", false)]
    [InlineData("/{tenantId}/products/{everything}", "/1/products/1", true)]
    public void Should_not_match_when_placeholder_appears_after_query_start(string urlPathTemplate, string requestPath, bool shouldMatch)
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = urlPathTemplate,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.ShouldMatchWithRegex(requestPath, shouldMatch);
    }

    [Theory]
    [Trait("Bug", "2132")]
    [InlineData("/api/v1/abc?{everything}", "/api/v1/abc2/apple", false)]
    [InlineData("/api/v1/abc2/{everything}", "/api/v1/abc2/apple", true)]
    public void Should_not_match_with_query_param_wildcard(string urlPathTemplate, string requestPath, bool shouldMatch)
    {
        // Arrange
        var fileRoute = new FileRoute
        {
            UpstreamPathTemplate = urlPathTemplate,
        };

        // Act
        var result = _creator.Create(fileRoute);

        // Assert
        result.ShouldMatchWithRegex(requestPath, shouldMatch);
    }

    [Fact]
    [Trait("Feat", "1348")]
    [Trait("Bug", "2246")]
    public void GetRegex_NoKey_ReturnsNull()
    {
        // Act
        var actual = GetRegex.Invoke(_creator, new object[] { string.Empty });

        // Assert
        actual.ShouldBeNull();
    }

    [Fact]
    [Trait("Feat", "1348")]
    [Trait("Bug", "2246")]
    public void CreateTemplate_PatternProperty_NullChecks()
    {
        // Act
        string nullTemplate = null;
        var actual = CreateTemplate.Invoke(_creator, new object[] { nullTemplate, 0, false, null }) as UpstreamPathTemplate;

        // Assert
        actual.ShouldNotBeNull();
        actual.Pattern.ShouldNotBeNull().ToString().ShouldBe("$^");
    }

    [Theory]
    [InlineData("/v3/Orders/$query", @"^(?i)/v3/Orders/\$query$")]
    [InlineData("/api/{id}/$count", @"^(?i)/api/[^/]+/\$count$")]
    [InlineData("/odata/Products(1)", @"^(?i)/odata/Products\(1\)$")]
    [InlineData("/odata/Products({key})", @"^(?i)/odata/Products\(.*\)$")]
    [InlineData("/odata/Orders?$filter={filter}", @"^(?i)/odata/Orders(/$|/\?|\?|$)\$filter=.*$")]
    [InlineData("/odata/Orders/?$filter={filter}", @"^(?i)/odata/Orders(/$|/\?|\?|$)\$filter=.*$")]
    [InlineData("/api/v1.0/items", @"^(?i)/api/v1\.0/items$")]
    [InlineData("/files/.well-known", @"^(?i)/files/\.well-known$")]
    [InlineData("/api/a+b", @"^(?i)/api/a\+b$")]
    [InlineData("/api/(v1", @"^(?i)/api/\(v1$")]
    [InlineData("/api/v1)", @"^(?i)/api/v1\)$")]
    [InlineData("/api/[v1", @"^(?i)/api/\[v1$")]
    [Trait("Bug", "2143")] // https://github.com/ThreeMammals/Ocelot/issues/2143
    [Trait("PR", "2430")] // https://github.com/ThreeMammals/Ocelot/pull/2430
    public void Should_escape_special_characters_of_template(string urlPathTemplate, string expectedTemplate)
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = urlPathTemplate,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Template.ShouldBe(expectedTemplate);
        result.Priority.ShouldBe(1);
    }

    [Theory]
    [InlineData("/v3/Orders/$query",
                "/v3/Orders/$query", true)]
    [InlineData("/v3/Orders/$query",
                "/v3/Orders/query", false)]
    [InlineData("/odata/$metadata",
                "/odata/$metadata", true)]
    [InlineData("/api/{id}/$count",
                "/api/5/$count", true)]
    [InlineData("/odata/Products(1)",
                "/odata/Products(1)", true)]
    [InlineData("/odata/Products({key})",
                "/odata/Products(1)", true)]
    [InlineData("/odata/Products({key})",
                "/odata/Products1", false)]
    [InlineData("/odata/Products({key})?$select={select}",
                "/odata/Products(1)?$select=Name", true)]
    [InlineData("/api/a+b",
                "/api/a+b", true)]
    [InlineData("/api/a+b",
                "/api/aab", false)]
    [InlineData("/api/v1.0/items",
                "/api/v1.0/items", true)]
    [InlineData("/api/v1.0/items",
                "/api/v1X0/items", false)]
    [InlineData("/api/v1.0/{everything}",
                "/api/v1.0", true)]
    [InlineData("/files/.well-known",
                "/files/.well-known", true)]
    [InlineData("/files/.well-known",
                "/files", false)]
    [InlineData("/api/items|admin",
                "/api/admin", false)]
    [Trait("Bug", "2143")] // https://github.com/ThreeMammals/Ocelot/issues/2143
    [Trait("PR", "2430")] // https://github.com/ThreeMammals/Ocelot/pull/2430
    public void Should_match_special_characters_of_template_literally(string urlPathTemplate, string requestPath, bool shouldMatch)
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = urlPathTemplate,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.ShouldMatchWithRegex(requestPath, shouldMatch);
    }

    /// <summary>
    /// OData v4.02 Part 2 URL Conventions, section 4 Resource Path.
    /// URL examples from sections 4.1-4.16 are expected to match literally;
    /// section 4.17 is excluded because its examples pass query options in a request body.
    /// </summary>
    [Theory(DisplayName = "Match OData v4.02 Resource Path specification examples literally")]
    [InlineData("/$metadata")] // Example 5 -> Addressing the Model for a Service -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheModelforaService
    [InlineData("/$metadata?$format=json")] // Example 6 -> Addressing the Model for a Service -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheModelforaService
    [InlineData("/$batch")] // Example 7 -> Addressing the Batch Endpoint for a Service -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheBatchEndpointforaService
    [InlineData("/Products")] // Example 8 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/ProductsByCategoryId(categoryId=2)")] // Example 9 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/ProductsByColor(color=@color)?@color='red'")] // Example 10 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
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
    [InlineData("/$entity?$id=Products(0)")] // Example 25 -> Resolving an Entity-Id -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ResolvinganEntityId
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
    [InlineData("/Categories(1)/Products/$ref?$id=../../Products(0)")] // Example 31 -> Addressing References between Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingReferencesbetweenEntities
    [InlineData("/Categories(1)/Products(0)/$ref")] // Example 31 -> Addressing References between Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingReferencesbetweenEntities
    [InlineData("/Products(0)/Category/$ref")] // Example 31 -> Addressing References between Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingReferencesbetweenEntities
    [InlineData("/Employees(23)/self.PendingLeaveRequests(StartDate=@start,EndDate=@end,Approver=@approver)?@start=now()&@end=now() add duration'P14D'&@approver=Manager")] // Example 32 -> Addressing Functions -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingFunctions
    [InlineData("/PendingLeaveRequests(Requester=@requester,StartDate=@start,EndDate=@end,Approver=@approver)?@requester=$root/services/Employee(23)&@start=now()&@end=now() add duration'P14D'&@approver=$root/services/Employee(23)/Manager")] // Example 32 -> Addressing Functions -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingFunctions
    [InlineData("/Categories(1)/Products/$count")] // Example 33 -> Addressing the Count of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCountofaCollection
    [InlineData("/Products/$count")] // Example 34 -> Addressing the Count of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCountofaCollection
    [InlineData("/Categories?$filter=Products/$count gt 0")] // Example 35 -> Addressing the Count of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCountofaCollection
    [InlineData("/Categories?$filter=Products/$count($filter=Price gt 5.00) gt 2")] // Example 36 -> Addressing the Count of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCountofaCollection
    [InlineData("/Categories?$orderby=Products/$count")] // Example 37 -> Addressing the Count of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCountofaCollection
    [InlineData("/MainSupplier/Addresses/0")] // Example 38 -> Addressing a Member of an Ordered Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingaMemberofanOrderedCollection
    [InlineData("/Customers/Model.VipCustomer")] // Example 39 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Customers/Model.VipCustomer(1)")] // Example 40 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Customers(1)/Model.VipCustomer")] // Example 40 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Customers(1)/Address/Model.DetailedAddress/Location")] // Example 41 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Customers?$filter=Model.VipCustomer/PercentageOfVipPromotionProductsOrdered gt 80")] // Example 42 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Orders?$expand=Customer/Model.VipCustomer")] // Example 43 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Products/$filter(@foo)?@foo=Price lt 10&$filter=Color eq 'red'")] // Example 44 -> Addressing a Subset of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingaSubsetofaCollection
    [InlineData("/Products/$filter(@p)/$filter(@c)?@p=Price lt 10&@c=Color eq 'red'")] // Example 45 -> Addressing a Subset of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingaSubsetofaCollection
    [InlineData("/Categories?$filter=Products/$filter(Age gt 3)/$count lt 10")] // Example 46 -> Addressing a Subset of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingaSubsetofaCollection
    [InlineData("/Products/$filter(@foo)/Special.Cluster?@foo=Age gt 3")] // Example 47 -> Addressing a Subset of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingaSubsetofaCollection
    [InlineData("/Pictures('Sunset4321299432')/$value")] // Example 48 -> Addressing the Media Stream of a Media Entity -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheMediaStreamofaMediaEntity
    [InlineData("/$crossjoin(Products,Sales)?$filter=Products/ID eq Sales/ProductID")] // Example 49 -> Addressing the Cross Join of Entity Sets -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCrossJoinofEntitySets
    [InlineData("/$all?$search=red")] // Example 50 -> Addressing All Entities in a Service -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingAllEntitiesinaService
    [InlineData("/$all/Model.Customer?$filter=contains(Name,'red')")] // Example 51 -> Addressing All Entities in a Service -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingAllEntitiesinaService
    [Trait("Bug", "2143")] // https://github.com/ThreeMammals/Ocelot/issues/2143
    [Trait("PR", "2430")] // https://github.com/ThreeMammals/Ocelot/pull/2430
    [Trait("Docs", "https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ResourcePath")]
    public void Should_match_OData_v4_02_ResourcePath_spec_examples(string resourcePath)
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = resourcePath,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.ShouldMatchWithRegex(resourcePath, true);
    }

    private static Type Me { get; } = typeof(UpstreamTemplatePatternCreator);
    private static MethodInfo GetRegex { get; } = Me.GetMethod(nameof(GetRegex), BindingFlags.NonPublic | BindingFlags.Instance);
    private static MethodInfo CreateTemplate { get; } = Me.GetMethod(nameof(CreateTemplate), BindingFlags.NonPublic | BindingFlags.Instance);
}

internal static class UpstreamPathTemplateExtensions
{
    public static void ShouldMatchWithRegex(this UpstreamPathTemplate actual, string requestPath, bool shouldMatch)
    {
        var match = Regex.Match(requestPath, actual.Template);
        Assert.Equal(shouldMatch, match.Success);
    }
}
