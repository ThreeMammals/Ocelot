using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Responses;
using Ocelot.Security;
using Ocelot.UnitTests.DependencyInjection;

namespace Ocelot.UnitTests.Security;

public class ServiceCollectionExtensionsTests : DepInjectionUnitTest
{
    [Fact]
    public void AddOcelotSecurity_Default_RegistersDefaultImplementations()
    {
        // Arrange, Act
        var actual = Services.AddOcelotSecurity();

        // Assert
        Assert.Same(Services, actual);
        AssertSingleton<ISecurityOptionsCreator, SecurityOptionsCreator>();
        AssertSingleton<ISecurityPolicy, IPSecurityPolicy>();
    }

    [Fact]
    public void AddOcelotSecurity_Generic_RegistersCustomPolicy()
    {
        // Arrange, Act
        var actual = Services.AddOcelotSecurity<FakeSecurityPolicy>();

        // Assert
        Assert.Same(Services, actual);
        AssertSingleton<ISecurityOptionsCreator, SecurityOptionsCreator>();
        AssertSingleton<ISecurityPolicy, FakeSecurityPolicy>();
    }

    [Fact]
    public void AddOcelotSecurity_Generic_RemovesExistingPolicies()
    {
        // Arrange
        Services.AddOcelotSecurity<FirstFakeSecurityPolicy>();

        // Act
        Services.AddOcelotSecurity<FakeSecurityPolicy>();

        // Assert
        Assert.Single(Services.Where(d => d.ServiceType == typeof(ISecurityPolicy)));
        AssertSingleton<ISecurityPolicy, FakeSecurityPolicy>();
    }

    private sealed class FirstFakeSecurityPolicy : ISecurityPolicy
    {
        public Response Security(DownstreamRoute downstreamRoute, HttpContext context) => new OkResponse();
        public Task<Response> SecurityAsync(DownstreamRoute downstreamRoute, HttpContext context) => Task.FromResult<Response>(new OkResponse());
    }

    private sealed class FakeSecurityPolicy : ISecurityPolicy
    {
        public Response Security(DownstreamRoute downstreamRoute, HttpContext context) => new OkResponse();
        public Task<Response> SecurityAsync(DownstreamRoute downstreamRoute, HttpContext context) => Task.FromResult<Response>(new OkResponse());
    }
}
