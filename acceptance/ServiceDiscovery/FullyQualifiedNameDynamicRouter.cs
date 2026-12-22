using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Ocelot.ServiceDiscovery;

namespace Ocelot.Acceptance.ServiceDiscovery.Custom;

public sealed class FullyQualifiedNameDynamicRouter(
    IHttpContextAccessor contextAccessor, IConfiguration configuration)
    : MultipleSegmentUrlPathDynamicRouter(contextAccessor, configuration)
{
    protected override char Delimiter => '#';
}
