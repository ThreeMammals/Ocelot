using Microsoft.Extensions.DependencyInjection;
using Ocelot.DependencyInjection;
using Ocelot.ServiceFabric;

namespace Ocelot.Acceptance.ServiceFabric;
using static Ocelot.Acceptance.ServiceFabric.ServiceFabricAcceptanceSteps;

public static class ServiceFabricAcceptanceSteps
{
    public static void WithServiceFabric(IServiceCollection services)
        => services.AddOcelot().AddServiceFabric();
}
