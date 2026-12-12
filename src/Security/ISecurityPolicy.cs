using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Responses;

namespace Ocelot.Security;

public interface ISecurityPolicy
{
    Response Security(DownstreamRoute route, HttpContext context);
    Task<Response> SecurityAsync(DownstreamRoute route, HttpContext context); // TODO Add CancellationToken opt-parameter
}
