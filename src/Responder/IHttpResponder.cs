using Microsoft.AspNetCore.Http;
using Ocelot.Middleware;
using Microsoft.Extensions.Primitives;

namespace Ocelot.Responder;

public interface IHttpResponder
{
    Task SetResponseOnHttpContext(HttpContext context, DownstreamResponse response);

    void SetErrorResponseOnContext(HttpContext context, int statusCode);

    Task SetErrorResponseOnContext(HttpContext context, DownstreamResponse response);

    void SetAuthChallengeOnContext(HttpContext context, StringValues challenge);
}
