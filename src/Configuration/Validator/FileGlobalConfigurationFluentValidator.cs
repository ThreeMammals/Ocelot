using FluentValidation;
using Ocelot.Configuration.File;
using Ocelot.ServiceDiscovery;

namespace Ocelot.Configuration.Validator;

public class FileGlobalConfigurationFluentValidator : AbstractValidator<FileGlobalConfiguration>
{
    public FileGlobalConfigurationFluentValidator(
        FileQoSOptionsFluentValidator qosValidator,
        FileAuthenticationOptionsValidator authValidator)
    {
        RuleFor(configuration => configuration.QoSOptions)
            .SetValidator(qosValidator);

        RuleFor(configuration => configuration.AuthenticationOptions)
            .SetValidator(authValidator);

        When(configuration => configuration.DynamicRouting is not null, () =>
            RuleFor(configuration => configuration.DynamicRouting.Router)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("DynamicRouting.Router is required when DynamicRouting is configured.")
                .Must(router => DynamicRouterDispatcher.TryResolve(router, out _))
                .WithMessage("DynamicRouting.Router '{PropertyValue}' must be a concrete IDynamicRouting type name in Ocelot.ServiceDiscovery or a fully qualified type name."));

        RuleForEach(configuration => configuration.DownstreamHosts)
            .Must((configuration, alias) => DownstreamHostError(configuration, alias) is null)
            .WithMessage((configuration, alias) => $"Downstream host alias '{alias.Key}' in {nameof(FileConfiguration.GlobalConfiguration)}.{nameof(FileGlobalConfiguration.DownstreamHosts)} {DownstreamHostError(configuration, alias)}");
    }

    /// <summary>Checks the definition of the downstream host alias.</summary>
    /// <param name="configuration">The global configuration with all aliases.</param>
    /// <param name="alias">The name and the definition of the alias.</param>
    /// <returns>The end of the error message for the first failed check, or <see langword="null"/> if the definition is valid.</returns>
    private static string DownstreamHostError(FileGlobalConfiguration configuration, KeyValuePair<string, FileHostAndPort> alias)
    {
        var (name, host) = (alias.Key, alias.Value);
        if (host is null)
        {
            return $"has no definition! It must be an object, for example: \"{name}\": {{ \"{nameof(host.Host)}\": \"localhost\", \"{nameof(host.Port)}\": 5005 }}.";
        }

        if (string.IsNullOrWhiteSpace(host.Host))
        {
            return $"has no {nameof(host.Host)}!";
        }

        if (Uri.CheckHostName(host.Host) == UriHostNameType.Unknown)
        {
            return $"has {nameof(host.Host)} '{host.Host}' which is neither a host name nor an IP address! Set the port in {nameof(host.Port)} of the alias and the scheme in {nameof(FileRoute.DownstreamScheme)} of the route. An alias cannot refer to another alias.";
        }

        if (host.Port < IPEndPoint.MinPort || host.Port > IPEndPoint.MaxPort)
        {
            return $"has {nameof(host.Port)} {host.Port} which is not between {IPEndPoint.MinPort} and {IPEndPoint.MaxPort}! Zero means the default port of the downstream scheme.";
        }

        var twin = configuration.DownstreamHosts.Keys
            .TakeWhile(other => other != name)
            .FirstOrDefault(other => name.Equals(other, StringComparison.OrdinalIgnoreCase));
        return twin is null ? null
            : $"is already defined as '{twin}'! The names of aliases are not case-sensitive.";
    }
}
