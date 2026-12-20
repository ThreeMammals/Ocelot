using Ocelot.Authorization;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Infrastructure.Claims;
using Ocelot.Responses;
using System.Security.Claims;

namespace Ocelot.UnitTests.Authorization;

public class ClaimsAuthorizerTests : UnitTest
{
    private ClaimsAuthorizer _claimsAuthorizer;
    private ClaimsPrincipal _claimsPrincipal;
    private Dictionary<string, string> _requirement;
    private List<PlaceholderNameAndValue> _urlPathPlaceholderNameAndValues;
    private Response<bool> _result;

    public ClaimsAuthorizerTests()
    {
        _claimsAuthorizer = new ClaimsAuthorizer(new ClaimsParser());
    }

    [Fact]
    public void Should_authorize_user()
    {
        // Arrange
        GivenAClaimsPrincipal("UserType", "registered");
        GivenARouteClaimsRequirement("UserType", "registered");

        // Act
        WhenICallTheAuthorizer();

        // Assert
        ThenTheUserIsAuthorized();
    }

    [Fact]
    public void Should_authorize_dynamic_user()
    {
        // Arrange
        GivenAClaimsPrincipal("userid", "14");
        GivenARouteClaimsRequirement("userid", "{userId}");
        GivenAPlaceHolderNameAndValueList([
            new("{userId}", "14"),
        ]);

        // Act
        WhenICallTheAuthorizer();

        // Assert
        ThenTheUserIsAuthorized();
    }

    [Fact]
    public void Should_not_authorize_dynamic_user()
    {
        // Arrange
        GivenAClaimsPrincipal("userid", "15");
        GivenARouteClaimsRequirement("userid", "{userId}");
        GivenAPlaceHolderNameAndValueList([
            new("{userId}", "14"),
        ]);

        // Act
        WhenICallTheAuthorizer();

        // Assert
        ThenTheUserIsntAuthorized();
    }

    [Fact]
    [Trait("PR", "1337")]
    public void Should_not_authorize_dynamic_user_without_matching_placeholder()
    {
        GivenAClaimsPrincipal("userid", "14");
        GivenARouteClaimsRequirement("userid", "{userId}");
        GivenAPlaceHolderNameAndValueList([]);

        WhenICallTheAuthorizer();

        ThenTheUserIsntAuthorized();
        _result.Errors.Single().ShouldBeOfType<ClaimValueNotAuthorizedError>();
    }

    [Fact]
    [Trait("PR", "1337")]
    public void Should_not_authorize_dynamic_user_with_ambiguous_matching_placeholders()
    {
        GivenAClaimsPrincipal("userid", "14");
        GivenARouteClaimsRequirement("userid", "{userId}");
        GivenAPlaceHolderNameAndValueList([
            new("{userId}", "14"),
            new("{userId}", "15"),
        ]);

        WhenICallTheAuthorizer();

        ThenTheUserIsntAuthorized();
        _result.Errors.Single().ShouldBeOfType<ClaimValueNotAuthorizedError>();
    }

    [Fact]
    public void Should_authorize_user_multiple_claims_of_same_type()
    {
        // Arrange
        GivenAClaimsPrincipal([
            new("UserType", "guest"),
            new("UserType", "registered")
        ]);
        GivenARouteClaimsRequirement("UserType", "registered");

        // Act
        WhenICallTheAuthorizer();

        // Assert
        ThenTheUserIsAuthorized();
    }

    [Fact]
    public void Should_not_authorize_user()
    {
        // Arrange
        GivenAClaimsPrincipal([]);
        GivenARouteClaimsRequirement("UserType", "registered");

        // Act
        WhenICallTheAuthorizer();

        // Assert
        ThenTheUserIsntAuthorized();
    }

    [Fact]
    [Trait("PR", "1337")]
    public void Should_not_authorize_user_with_different_claim_value()
    {
        GivenAClaimsPrincipal("UserType", "guest");
        GivenARouteClaimsRequirement("UserType", "registered");

        WhenICallTheAuthorizer();

        ThenTheUserIsntAuthorized();
        _result.Errors.Single().ShouldBeOfType<ClaimValueNotAuthorizedError>();
    }

    [Fact]
    [Trait("PR", "1337")]
    public void Should_not_authorize_user_when_claim_parser_returns_error()
    {
        var parserError = new CannotFindClaimError("Unable to read claims");
        var parser = new Mock<IClaimsParser>();
        parser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), It.IsAny<string>()))
            .Returns(new ErrorResponse<List<string>>(parserError));
        GivenAClaimsAuthorizer(parser.Object);
        GivenAClaimsPrincipal();
        GivenARouteClaimsRequirement("UserType", "registered");

        WhenICallTheAuthorizer();

        ThenTheUserIsntAuthorized();
        _result.Errors.Single().ShouldBeSameAs(parserError);
    }

    [Fact]
    [Trait("PR", "1337")]
    public void Should_not_authorize_user_when_claim_parser_returns_null_values()
    {
        var parser = new Mock<IClaimsParser>();
        parser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), It.IsAny<string>()))
            .Returns(new OkResponse<List<string>>(null));
        GivenAClaimsAuthorizer(parser.Object);
        GivenAClaimsPrincipal();
        GivenARouteClaimsRequirement("UserType", "registered");

        WhenICallTheAuthorizer();

        ThenTheUserIsntAuthorized();
        _result.Errors.Single().ShouldBeOfType<UserDoesNotHaveClaimError>();
    }

    /// <summary>
    /// Verifies that an absent required value is treated like the ASP.NET Core <c>RequireClaim(claimType)</c> policy overload:
    /// the principal must have the claim type, but its value is unrestricted.
    /// </summary>
    /// <remarks>
    /// <para>Claims-based authorization: <see href="https://learn.microsoft.com/aspnet/core/security/authorization/claims"/>.</para>
    /// <para>Policy-based authorization: <see href="https://learn.microsoft.com/aspnet/core/security/authorization/policies"/>.</para>
    /// <para><see href="https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authorization.authorizationpolicybuilder.requireclaim">AuthorizationPolicyBuilder.RequireClaim</see>.</para>
    /// </remarks>
    [Theory]
    [Trait("PR", "1337")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Should_authorize_user_with_required_claim_type_only_to_mimic_RequireClaim_claimType(string requiredValue)
    {
        GivenAClaimsPrincipal("UserType", "registered");
        GivenARouteClaimsRequirement("UserType", requiredValue);

        WhenICallTheAuthorizer();

        ThenTheUserIsAuthorized();
    }

    [Theory]
    [Trait("PR", "1337")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Should_not_authorize_user_without_required_claim_type(string requiredValue)
    {
        GivenAClaimsPrincipal();
        GivenARouteClaimsRequirement("UserType", requiredValue);

        WhenICallTheAuthorizer();

        ThenTheUserIsntAuthorized();
    }

    private void GivenAClaimsPrincipal(ClaimsPrincipal principal = null) => _claimsPrincipal = principal ?? new();
    private void GivenAClaimsPrincipal(params Claim[] claims) => _claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
    private void GivenAClaimsPrincipal(string claimType, string claimValue) => GivenAClaimsPrincipal([new Claim(claimType, claimValue)]);

    private void GivenAClaimsAuthorizer(IClaimsParser claimsParser)
    {
        _claimsAuthorizer = new ClaimsAuthorizer(claimsParser);
    }

    private void GivenARouteClaimsRequirement(string claimType, string claimValue)
    {
        _requirement = new Dictionary<string, string>
        {
            { claimType, claimValue },
        };
    }

    private void GivenAPlaceHolderNameAndValueList(List<PlaceholderNameAndValue> urlPathPlaceholderNameAndValues)
    {
        _urlPathPlaceholderNameAndValues = urlPathPlaceholderNameAndValues;
    }

    private void WhenICallTheAuthorizer()
    {
        _result = _claimsAuthorizer.Authorize(_claimsPrincipal, _requirement, _urlPathPlaceholderNameAndValues);
    }

    private void ThenTheUserIsAuthorized()
    {
        _result.Data.ShouldBe(true);
    }

    private void ThenTheUserIsntAuthorized()
    {
        _result.Data.ShouldBe(false);
    }
}
