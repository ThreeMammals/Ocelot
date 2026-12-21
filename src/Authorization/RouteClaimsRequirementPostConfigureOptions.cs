using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Ocelot.Configuration.File;
using Ocelot.DependencyInjection;

namespace Ocelot.Authorization;

public sealed class RouteClaimsRequirementPostConfigureOptions : IPostConfigureOptions<FileConfiguration>
{
    private readonly IConfiguration _configuration;

    public RouteClaimsRequirementPostConfigureOptions(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public void PostConfigure(string name, FileConfiguration options)
    {
        if (options is null)
            return;

        options.Routes ??= [];
        var routes = _configuration.OcelotRoutes();
        for (var i = 0; i < options.Routes.Count; i++)
        {
            var routeClaims = routes.GetSection($"{i}:{nameof(FileRoute.RouteClaimsRequirement)}");
            var requirements = ReadRequirements(routeClaims);
            if (requirements.Count > 0)
            {
                var route = options.Routes[i];
                route.RouteClaimsRequirement = requirements;
            }
        }
    }

    private static Dictionary<string, string> ReadRequirements(IConfigurationSection section)
    {
        var requirements = new Dictionary<string, string>();
        foreach (var child in section.GetChildren())
        {
            ReadRequirements(child, child.Key, requirements);
        }
        return requirements;
    }

    private static void ReadRequirements(IConfigurationSection section, string key, Dictionary<string, string> requirements)
    {
        var children = section.GetChildren().ToArray();
        if (section.Value is not null || children.Length == 0)
        {
            requirements[key] = section.Value;
        }
        foreach (var child in children)
        {
            ReadRequirements(child, ConfigurationPath.Combine(key, child.Key), requirements);
        }
    }
}
