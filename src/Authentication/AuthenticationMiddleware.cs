using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using Ocelot.Configuration;
using Ocelot.Infrastructure.Extensions;
using Ocelot.Logging;
using Ocelot.Middleware;

namespace Ocelot.Authentication;

public class AuthenticationMiddleware : OcelotMiddleware
{
    private readonly RequestDelegate _next;
    private const string AuthenticationSchemeProperty = "AuthenticationScheme";

    public AuthenticationMiddleware(RequestDelegate next, IOcelotLoggerFactory loggerFactory)
        : base(loggerFactory.CreateLogger<AuthenticationMiddleware>())
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context)
    {
        var request = context.Request;
        var path = context.Request.Path;
        var route = context.Items.DownstreamRoute();

        if (request.IsForwardedAsOptions(route) || !route.IsAuthenticated)
        {
            Logger.LogInformation(() => $"No authentication is required for the path '{path}' in the route {route.Name()}.");
            await _next(context);
            return;
        }

        Logger.LogInformation(() => $"The path '{path}' is an authenticated route! {MiddlewareName} checking if client is authenticated...");

        var result = await AuthenticateAsync(context, route);
        if (result.Principal?.Identity == null)
        {
            await ChallengeAsync(context, route, result);
            SetUnauthenticatedError(context, path, null);
            return;
        }

        context.User = result.Principal;
        if (context.User.Identity.IsAuthenticated)
        {
            Logger.LogInformation(() => $"Client has been authenticated for path '{path}' by '{context.User.Identity.AuthenticationType}' scheme.");
            await _next.Invoke(context);
            return;
        }

        await ChallengeAsync(context, route, result);
        SetUnauthenticatedError(context, path, context.User.Identity.Name);
    }

    private void SetUnauthenticatedError(HttpContext httpContext, string path, string userName)
    {
        var reason = string.IsNullOrEmpty(userName) ? "was unauthenticated!" : $"by '{userName}' was unauthenticated!";
        var error = new UnauthenticatedError($"Request for authenticated route '{path}' {reason}");
        Logger.LogWarning(() => $"Client has NOT been authenticated for path '{path}' and pipeline error set. {error};");
        httpContext.Items.SetError(error);
    }

    protected virtual async Task<AuthenticateResult> AuthenticateAsync(HttpContext context, DownstreamRoute route)
    {
        var notEmptySchemes = route.AuthenticationOptions.AuthenticationProviderKeys
            .Where(s => s.IsNotEmpty());
        AuthenticateResult result = null;
        foreach (var scheme in notEmptySchemes)
        {
            try
            {
                result = await context.AuthenticateAsync(scheme);
                if (result?.Succeeded == true)
                {
                    return result;
                }
                result = AddAuthenticationScheme(result, scheme);
            }
            catch (Exception e)
            {
                result = AuthenticateResult.Fail(e, CreateAuthenticationProperties(scheme));
                Logger.LogWarning(() =>
                    $"Unable to authenticate the client for route '{route.Name()}' using the {scheme} authentication scheme due to error: {e.Message}");
            }
        }

        if (result == null)
        {
            var scheme = route.AuthenticationOptions.AuthenticationProviderKeys
                .FirstOrDefault(s => s.IsNotEmpty());
            return scheme.IsEmpty()
                ? AuthenticateResult.NoResult()
                : AuthenticateResult.Fail("No authentication result", CreateAuthenticationProperties(scheme));
        }
        return result;
    }

    private static AuthenticateResult AddAuthenticationScheme(AuthenticateResult result, string scheme)
    {
        var properties = CreateAuthenticationProperties(scheme);
        return result?.Failure != null
            ? AuthenticateResult.Fail(result.Failure, properties)
            : AuthenticateResult.Fail("No authentication result", properties);
    }

    private static AuthenticationProperties CreateAuthenticationProperties(string scheme)
    {
        var properties = new AuthenticationProperties();
        properties.Items[AuthenticationSchemeProperty] = scheme;
        return properties;
    }

    protected virtual async Task ChallengeAsync(HttpContext context, DownstreamRoute route, AuthenticateResult status)
    {
        // Perform a challenge. This populates the WWW-Authenticate header on the response
        var scheme = status.Properties?.Items.TryGetValue(AuthenticationSchemeProperty, out var failedScheme) == true
            ? failedScheme
            : route.AuthenticationOptions.AuthenticationProviderKeys.FirstOrDefault(s => s.IsNotEmpty());
        if (scheme.IsEmpty())
        {
            return;
        }
        await context.ChallengeAsync(scheme);

        // Since the response gets re-created down the pipeline, we store the challenge in the Items, so we can re-apply it when sending the response
        if (!context.Response.Headers.TryGetValue(HeaderNames.WWWAuthenticate, out var wwwAuthenticate) ||
            wwwAuthenticate.Count == 0)
        {
            context.Response.Headers.Append(HeaderNames.WWWAuthenticate, scheme);
            wwwAuthenticate = scheme;
        }
        context.Items.SetAuthChallenge(wwwAuthenticate);
    }
}
