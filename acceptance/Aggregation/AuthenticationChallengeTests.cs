using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using Ocelot.Configuration.File;
using Ocelot.Middleware;
using System.Net.Http.Headers;
using Ocelot.Acceptance.Authentication;

namespace Ocelot.Acceptance.Aggregation;

public sealed class AuthenticationChallengeTests : AggregationSteps
{
    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_copy_auth_challenge_to_every_aggregated_downstream_request()
    {
        var ports = GivenPorts(2);
        var route1 = GivenAggRoute(ports[0], "Laura", "/laura");
        var route2 = GivenAggRoute(ports[1], "Tom", "/tom");
        var configuration = GivenConfiguration(route1, route2);
        var authorizationSeen = new bool[2];

        GivenThereIsAServiceRunningOn(ports[0], "/", context =>
        {
            authorizationSeen[0] = context.Request.Headers.ContainsKey(HeaderNames.Authorization);
            context.Response.StatusCode = StatusCodes.Status200OK;
            return context.Response.WriteAsync("{\"name\":\"Laura\"}", context.RequestAborted);
        });
        GivenThereIsAServiceRunningOn(ports[1], "/", context =>
        {
            authorizationSeen[1] = context.Request.Headers.ContainsKey(HeaderNames.Authorization);
            context.Response.StatusCode = StatusCodes.Status200OK;
            return context.Response.WriteAsync("{\"name\":\"Tom\"}", context.RequestAborted);
        });
        GivenThereIsAConfiguration(configuration);

        var pipeline = new OcelotPipelineConfiguration
        {
            PreAuthenticationMiddleware = async (context, next) =>
            {
                context.Items.SetAuthChallenge(new StringValues("Bearer"));
                await next.Invoke();
            },
        };
        await GivenOcelotIsRunningAsync(WithBasicConfiguration, WithAddOcelot,
            configureApp: async app => await app.UseOcelot(pipeline));
        ocelotClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "secret");

        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheStatusCodeShouldBeOk();
        Assert.True(authorizationSeen[0]);
        Assert.True(authorizationSeen[1]);
    }

    [Fact]
    [Trait("PR", "1387")]
    public async Task Should_copy_all_downstream_www_authenticate_headers_to_original_response()
    {
        var ports = GivenPorts(2);
        var route1 = GivenAggRoute(ports[0], "Laura", "/laura");
        var route2 = GivenAggRoute(ports[1], "Tom", "/tom");
        var configuration = GivenConfiguration(route1, route2);

        GivenThereIsAServiceRunningOn(ports[0], "/", context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.Append(HeaderNames.WWWAuthenticate, "Basic realm=\"laura\"");
            return context.Response.WriteAsync(string.Empty, context.RequestAborted);
        });
        GivenThereIsAServiceRunningOn(ports[1], "/", context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.Append(HeaderNames.WWWAuthenticate, "Bearer error=\"invalid_token\"");
            return context.Response.WriteAsync(string.Empty, context.RequestAborted);
        });
        GivenThereIsAConfiguration(configuration);
        await GivenOcelotIsRunningAsync(WithBasicConfiguration, WithAddOcelot);

        await WhenIGetUrlOnTheApiGateway("/");

        ThenTheResponseHeaderIs(
            HeaderNames.WWWAuthenticate,
            "Basic realm=\"laura\",Bearer error=\"invalid_token\"");
    }
}
