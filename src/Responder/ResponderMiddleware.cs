using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Ocelot.Errors;
using Ocelot.Infrastructure.Extensions;
using Ocelot.Logging;
using Ocelot.Middleware;

namespace Ocelot.Responder;

/// <summary>
/// Completes and returns the request and request body, if any pipeline errors occured then sets the appropriate HTTP status code instead.
/// </summary>
public class ResponderMiddleware : OcelotMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IHttpResponder _responder;
    private readonly IErrorsToHttpStatusCodeMapper _codeMapper;

    public ResponderMiddleware(RequestDelegate next,
        IHttpResponder responder, IOcelotLoggerFactory loggerFactory, IErrorsToHttpStatusCodeMapper codeMapper)
        : base(loggerFactory.CreateLogger<ResponderMiddleware>())
    {
        _next = next;
        _responder = responder;
        _codeMapper = codeMapper;
    }

    public async Task Invoke(HttpContext context)
    {
        await _next.Invoke(context);

        var errors = context.Items.Errors();
        if (errors.Count > 0)
        {
            Logger.LogWarning(() => $"{MiddlewareName} found {errors.Count} error{errors.Count.Plural()} ->{errors.ToErrorString(true, true)}Setting error response for request: {context.Request.Method} {context.Request.Path}");
            await SetErrorResponse(context, errors);
            return;
        }

        // We are going to dispose the http request message and content in
        // this middleware (no further use). That's why we are using the 'using' statement.
        using var response = context.Items.DownstreamResponse();
        if (response == null)
        {
            Logger.LogDebug(() => $"Pipeline was terminated early in {MiddlewareName}");
            return;
        }

        Logger.LogDebug("No pipeline errors: setting and returning completed response...");
        var challenge = context.Items.AuthChallenge();
        if (challenge.Count > 0)
        {
            _responder.SetAuthChallengeOnContext(context, challenge);
        }
        await _responder.SetResponseOnHttpContext(context, response);
    }

    private async Task SetErrorResponse(HttpContext context, List<Error> errors)
    {
        // TODO The exception/error handling should be reviewed and refactored.
        var statusCode = _codeMapper.Map(errors);
        _responder.SetErrorResponseOnContext(context, statusCode);

        if (errors.Any(e => e.Code == OcelotErrorCode.QuotaExceededError))
        {
            var response = context.Items.DownstreamResponse();
            await _responder.SetErrorResponseOnContext(context, response);
        }

        if (errors.Any(e => e.Code == OcelotErrorCode.UnauthenticatedError))
        {
            var challenge = context.Items.AuthChallenge(); // TODO Read challenge value from error?
            if (challenge.Count > 0)
                _responder.SetAuthChallengeOnContext(context, challenge);
        }

        if (errors.Any(e => e.Code == OcelotErrorCode.ScopeNotAuthorizedError))
        {
            var route = context.Items.DownstreamRoute();
            var bearer = route?.AuthenticationOptions?.AuthenticationProviderKeys?
                .FirstOrDefault(IsBearer);
            var scopes = route?.AuthenticationOptions?.AllowedScopes?
                .Where(s => s.IsNotEmpty())
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (bearer.IsNotEmpty() && scopes?.Length > 0)
            {
                StringValues challenge = new($"{Bearer} error=\"insufficient_scope\", scope=\"{string.Join(" ", scopes)}\"");
                _responder.SetAuthChallengeOnContext(context, challenge);
            }
        }
    }

    private const string Bearer = JwtBearerDefaults.AuthenticationScheme;

    private static bool IsBearer(string scheme) => Bearer.Equals(scheme, StringComparison.OrdinalIgnoreCase);
}
