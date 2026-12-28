using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using Ocelot.Configuration;
using Ocelot.Infrastructure.Extensions;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Security;

namespace Ocelot.Authentication;

public class AuthenticationMiddleware : OcelotMiddleware
{
    private readonly RequestDelegate _next;
    private const string AuthenticationSchemeProperty = "AuthenticationScheme";
    private const string AuthenticationSchemesProperty = "AuthenticationSchemes";
    private const string AuthenticationFailureReasonProperty = "AuthenticationFailureReason";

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

        if (route.AuthenticationOptions.RequireHttps &&
            !context.Request.IsHttps &&
            (context.Request.Headers.ContainsKey(HeaderNames.Authorization) ||
             context.Request.Headers.ContainsKey("Proxy-Authorization")))
        {
            context.Items.SetError(new SecurityError(
                $"Credentials for authenticated route '{path}' must be sent over HTTPS."));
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
        var failedSchemes = new List<string>();
        foreach (var scheme in notEmptySchemes)
        {
            try
            {
                result = await context.AuthenticateAsync(scheme);
                if (result?.Succeeded == true)
                {
                    return result;
                }
                failedSchemes.Add(scheme);
                result = AddAuthenticationScheme(result, scheme);
            }
            catch (Exception e)
            {
                failedSchemes.Add(scheme);
                result = AuthenticateResult.Fail(e, CreateAuthenticationProperties(scheme, "invalid"));
                Logger.LogWarning(() =>
                    $"Unable to authenticate the client for route '{route.Name()}' using the {scheme} authentication scheme due to error: {e.Message}");
            }
        }

        var properties = CreateAuthenticationProperties(failedSchemes);
        return result == null
            ? AuthenticateResult.Fail("No authentication result", properties)
            : result.Failure != null
                ? AuthenticateResult.Fail(result.Failure, properties)
                : AuthenticateResult.Fail("No authentication result", properties);
    }

    private static AuthenticateResult AddAuthenticationScheme(AuthenticateResult result, string scheme)
    {
        var reason = result?.None == true ? "missing" : "invalid";
        var properties = CreateAuthenticationProperties(scheme, reason);
        return result?.Failure != null
            ? AuthenticateResult.Fail(result.Failure, properties)
            : AuthenticateResult.Fail("No authentication result", properties);
    }

    private static AuthenticationProperties CreateAuthenticationProperties(string scheme, string reason = "invalid")
    {
        var properties = new AuthenticationProperties();
        properties.Items[AuthenticationSchemeProperty] = scheme;
        properties.Items[AuthenticationSchemesProperty] = scheme;
        properties.Items[AuthenticationFailureReasonProperty] = reason;
        return properties;
    }

    private static AuthenticationProperties CreateAuthenticationProperties(IEnumerable<string> schemes)
    {
        var properties = new AuthenticationProperties();
        var failedSchemes = schemes
            .Where(s => s.IsNotEmpty())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (failedSchemes.Length > 0)
        {
            properties.Items[AuthenticationSchemeProperty] = failedSchemes[^1];
            properties.Items[AuthenticationSchemesProperty] = string.Join("\n", failedSchemes);
            properties.Items[AuthenticationFailureReasonProperty] = "invalid";
        }
        return properties;
    }

    protected virtual async Task ChallengeAsync(HttpContext context, DownstreamRoute route, AuthenticateResult status)
    {
        // Perform a challenge. This populates the WWW-Authenticate header on the response
        var schemes = GetFailedAuthenticationSchemes(status, route);
        if (schemes.Length == 0)
        {
            return;
        }

        foreach (var scheme in schemes)
        {
            var challengeBefore = context.Response.Headers.TryGetValue(HeaderNames.WWWAuthenticate, out var before)
                ? before.ToString()
                : string.Empty;
            await context.ChallengeAsync(scheme);
            var challengeAfter = context.Response.Headers.TryGetValue(HeaderNames.WWWAuthenticate, out var after)
                ? after.ToString()
                : string.Empty;
            if (challengeAfter.Equals(challengeBefore, StringComparison.Ordinal))
            {
                context.Response.Headers.Append(HeaderNames.WWWAuthenticate, scheme);
            }
        }

        ConfigureBearerChallenge(context, route, status);

        // Since the response gets re-created down the pipeline, we store the challenge in the Items, so we can re-apply it when sending the response
        if (context.Response.Headers.TryGetValue(HeaderNames.WWWAuthenticate, out var wwwAuthenticate))
        {
            context.Items.SetAuthChallenge(wwwAuthenticate);
        }
    }

    private static string[] GetFailedAuthenticationSchemes(AuthenticateResult status, DownstreamRoute route)
    {
        string[] schemes = [];
        if (status.Properties?.Items.TryGetValue(AuthenticationSchemesProperty, out var failedSchemes) == true &&
            failedSchemes.IsNotEmpty())
        {
            schemes = failedSchemes
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        else if (status.Properties?.Items.TryGetValue(AuthenticationSchemeProperty, out var failedScheme) == true &&
            failedScheme.IsNotEmpty())
        {
            schemes = [failedScheme];
        }

        if (schemes.Length == 0)
        {
            schemes = route.AuthenticationOptions.AuthenticationProviderKeys
                .Where(s => s.IsNotEmpty())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        return schemes
            .OrderBy(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ToArray();
    }

    private static void ConfigureBearerChallenge(HttpContext context, DownstreamRoute route, AuthenticateResult status)
    {
        var bearerConfigured = route.AuthenticationOptions.AuthenticationProviderKeys
            .Any(s => s.Equals("Bearer", StringComparison.OrdinalIgnoreCase));
        if (!bearerConfigured ||
            !context.Response.Headers.TryGetValue(HeaderNames.WWWAuthenticate, out var challenges))
        {
            return;
        }

        var invalid = status.Properties?.Items.TryGetValue(AuthenticationFailureReasonProperty, out var reason) == true &&
            reason == "invalid";
        var options = route.AuthenticationOptions;
        var parameters = new List<string>();
        if (options.BearerRealm.IsNotEmpty())
        {
            parameters.Add($"realm=\"{EscapeChallengeParameter(options.BearerRealm)}\"");
        }
        if (invalid)
        {
            parameters.Add("error=\"invalid_token\"");
        }
        if (invalid && options.BearerErrorDescription.IsNotEmpty())
        {
            parameters.Add($"error_description=\"{EscapeChallengeParameter(options.BearerErrorDescription)}\"");
        }
        if (options.BearerResourceMetadata.IsNotEmpty())
        {
            parameters.Add($"resource_metadata=\"{EscapeChallengeParameter(options.BearerResourceMetadata)}\"");
        }
        if (parameters.Count == 0)
        {
            return;
        }

        var configured = challenges
            .Where(c => c.IsNotEmpty())
            .Select(challenge =>
            {
                if (!challenge.TrimStart().StartsWith("Bearer", StringComparison.OrdinalIgnoreCase))
                {
                    return challenge;
                }

                var value = challenge.Trim();
                foreach (var parameter in parameters)
                {
                    var name = parameter[..parameter.IndexOf('=')];
                    if (value.Contains(name + "=", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var separator = value.Equals("Bearer", StringComparison.OrdinalIgnoreCase)
                        ? " "
                        : ", ";
                    value = value + separator + parameter;
                }
                return value;
            })
            .ToArray();
        context.Response.Headers[HeaderNames.WWWAuthenticate] = new StringValues(configured);
    }

    private static string EscapeChallengeParameter(string value)
        => value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);
}
