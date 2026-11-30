using System.Reflection;

namespace Ocelot.ServiceDiscovery;

internal static class DynamicRoutingType
{
    private static readonly Assembly Assembly = typeof(IDynamicRouting).Assembly;
    private static readonly string Namespace = typeof(IDynamicRouting).Namespace;

    public static bool TryResolve(string name, out Type type)
    {
        type = null;
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        type = name.Contains('.')
            ? AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(name, false, true))
                .FirstOrDefault(candidate => candidate is not null)
            : Assembly.GetType($"{Namespace}.{name}", false, true);

        return type is not null
            && type.IsClass
            && !type.IsAbstract
            && type != typeof(ConfigurableDynamicRouter)
            && typeof(IDynamicRouting).IsAssignableFrom(type);
    }
}
