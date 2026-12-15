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
    /// OData v4.02 Part 2 URL Conventions, sections 4 Resource Path and 5 Query Options.
    /// URL examples from sections 4.1-4.16 and 5 are expected to match literally; section 4.17 is excluded because its examples pass query options in a request body.
    /// </summary>
    /// <remarks>
    /// OData specification v4.02 (20 October 2026):
    /// <list type="bullet">
    /// <item><see href="https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ResourcePath">OData Version 4.02. Part 2: URL Conventions | 4 Resource Path</see></item>
    /// <item><see href="https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#QueryOptions">OData Version 4.02. Part 2: URL Conventions | 5 Query Options</see></item>
    /// </list>
    /// </remarks>
    [Theory(DisplayName = "Match OData v4.02 Resource Path and Query Options specification examples literally")]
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
    [InlineData("/$metadata?$format=json")] // Example 6 -> Addressing the Model for a Service -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheModelforaService
    [InlineData("/ProductsByColor(color=@color)?@color='red'")] // Example 10 -> Addressing Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingEntities
    [InlineData("/$entity?$id=Products(0)")] // Example 25 -> Resolving an Entity-Id -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#ResolvinganEntityId
    [InlineData("/Categories(1)/Products/$ref?$id=../../Products(0)")] // Example 31 -> Addressing References between Entities -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingReferencesbetweenEntities
    [InlineData("/Employees(23)/self.PendingLeaveRequests(StartDate=@start,EndDate=@end,Approver=@approver)?@start=now()&@end=now() add duration'P14D'&@approver=Manager")] // Example 32 -> Addressing Functions -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingFunctions
    [InlineData("/PendingLeaveRequests(Requester=@requester,StartDate=@start,EndDate=@end,Approver=@approver)?@requester=$root/services/Employee(23)&@start=now()&@end=now() add duration'P14D'&@approver=$root/services/Employee(23)/Manager")] // Example 32 -> Addressing Functions -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingFunctions
    [InlineData("/Categories?$filter=Products/$count gt 0")] // Example 35 -> Addressing the Count of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCountofaCollection
    [InlineData("/Categories?$filter=Products/$count($filter=Price gt 5.00) gt 2")] // Example 36 -> Addressing the Count of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCountofaCollection
    [InlineData("/Categories?$orderby=Products/$count")] // Example 37 -> Addressing the Count of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCountofaCollection
    [InlineData("/Customers?$filter=Model.VipCustomer/PercentageOfVipPromotionProductsOrdered gt 80")] // Example 42 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Orders?$expand=Customer/Model.VipCustomer")] // Example 43 -> Addressing Derived Types -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingDerivedTypes
    [InlineData("/Products/$filter(@foo)?@foo=Price lt 10&$filter=Color eq 'red'")] // Example 44 -> Addressing a Subset of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingaSubsetofaCollection
    [InlineData("/Products/$filter(@p)/$filter(@c)?@p=Price lt 10&@c=Color eq 'red'")] // Example 45 -> Addressing a Subset of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingaSubsetofaCollection
    [InlineData("/Categories?$filter=Products/$filter(Age gt 3)/$count lt 10")] // Example 46 -> Addressing a Subset of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingaSubsetofaCollection
    [InlineData("/Products/$filter(@foo)/Special.Cluster?@foo=Age gt 3")] // Example 47 -> Addressing a Subset of a Collection -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingaSubsetofaCollection
    [InlineData("/$crossjoin(Products,Sales)?$filter=Products/ID eq Sales/ProductID")] // Example 49 -> Addressing the Cross Join of Entity Sets -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingtheCrossJoinofEntitySets
    [InlineData("/$all?$search=red")] // Example 50 -> Addressing All Entities in a Service -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingAllEntitiesinaService
    [InlineData("/$all/Model.Customer?$filter=contains(Name,'red')")] // Example 51 -> Addressing All Entities in a Service -> https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html#AddressingAllEntitiesinaService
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
    public void Should_match_OData_v4_02_ResourcePath_and_QueryOptions_spec_examples(string url)
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = url,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.ShouldMatchWithRegex(url, true);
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
