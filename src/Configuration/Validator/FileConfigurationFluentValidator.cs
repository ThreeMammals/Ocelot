using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Errors;
using Ocelot.Infrastructure;
using Ocelot.Responses;
using Ocelot.ServiceDiscovery;

namespace Ocelot.Configuration.Validator;

/// <summary>Validation of a <see cref="FileConfiguration"/> objects.</summary>
public partial class FileConfigurationFluentValidator : AbstractValidator<FileConfiguration>, IConfigurationValidator
{
    private readonly IServiceProvider _provider;
    private readonly List<ServiceDiscoveryFinderDelegate> _serviceDiscoveryFinderDelegates;
    private const string MissingServiceDiscoveryProviderMessage = "Unable to start Ocelot, errors are: Unable to start Ocelot because either a Route or GlobalConfiguration are using ServiceDiscoveryOptions but no matching ServiceDiscoveryFinderDelegate has been registered in dependency injection container. Are you missing a package like Ocelot.Discovery.Consul and services.AddConsul(), or the package and registration for your configured service discovery provider?";

    public FileConfigurationFluentValidator(IServiceProvider provider, RouteFluentValidator routeFluentValidator, FileGlobalConfigurationFluentValidator fileGlobalConfigurationFluentValidator)
    {
        _provider = provider;
        _serviceDiscoveryFinderDelegates = provider
            .GetServices<ServiceDiscoveryFinderDelegate>()
            .ToList();

        RuleForEach(configuration => configuration.Routes)
            .SetValidator(routeFluentValidator);

        RuleFor(configuration => configuration.GlobalConfiguration)
            .SetValidator(fileGlobalConfigurationFluentValidator);

        RuleForEach(configuration => configuration.Routes)
            .Must((config, route) => IsNotDuplicateIn(route, config.Routes))
            .WithMessage((_, route) => $"{nameof(route)} {route.UpstreamPathTemplate} has duplicate");

        RuleForEach(configuration => configuration.Routes)
            .Must((config, route) => HaveServiceDiscoveryProviderRegistered(route, config.GlobalConfiguration.ServiceDiscoveryProvider))
            .WithMessage(MissingServiceDiscoveryProviderMessage);

        RuleForEach(configuration => configuration.Routes)
            .Must((_, route) => IsPlaceholderNotDuplicatedIn(route.UpstreamPathTemplate))
            .WithMessage((_, route) => $"{nameof(route.UpstreamPathTemplate)} '{route.UpstreamPathTemplate}' has duplicated placeholder");
        RuleForEach(configuration => configuration.Routes)
            .Must((_, route) => IsPlaceholderNotDuplicatedIn(route.DownstreamPathTemplate))
            .WithMessage((_, route) => $"{nameof(route.DownstreamPathTemplate)} '{route.DownstreamPathTemplate}' has duplicated placeholder");

        RuleFor(configuration => configuration.GlobalConfiguration.ServiceDiscoveryProvider)
            .Must(HaveServiceDiscoveryProviderRegistered)
            .WithMessage(MissingServiceDiscoveryProviderMessage);

        RuleForEach(configuration => configuration.Routes)
            .Must((config, route) => !UndefinedHostAliasesOf(route, config.GlobalConfiguration).Any())
            .WithMessage((config, route) => UndefinedHostAliasesMessage(route, config.GlobalConfiguration));

        RuleForEach(configuration => configuration.Routes)
            .Must((config, route) => IsNotDuplicateIn(route, config.Aggregates))
            .WithMessage((_, route) => $"{nameof(route)} {route.UpstreamPathTemplate} has duplicate aggregate");

        RuleForEach(configuration => configuration.Aggregates)
            .Must((config, aggregateRoute) => IsNotDuplicateIn(aggregateRoute, config.Aggregates))
            .WithMessage((_, aggregate) => $"{nameof(aggregate)} {aggregate.UpstreamPathTemplate} has duplicate aggregate");

        RuleForEach(configuration => configuration.Aggregates)
            .Must((config, aggregateRoute) => AllRoutesForAggregateExist(aggregateRoute, config.Routes))
            .WithMessage((_, aggregateRoute) => $"Routes for {nameof(aggregateRoute)} {aggregateRoute.UpstreamPathTemplate} either do not exist or do not have correct ServiceName property");

        RuleForEach(configuration => configuration.Aggregates)
            .Must((config, aggregateRoute) => DoesNotContainRoutesWithSpecificRequestIdKeys(aggregateRoute, config.Routes))
            .WithMessage((_, aggregateRoute) => $"{nameof(aggregateRoute)} {aggregateRoute.UpstreamPathTemplate} contains Route with specific RequestIdKey, this is not possible with Aggregates");
    }

    private bool HaveServiceDiscoveryProviderRegistered(FileRoute route, FileServiceDiscoveryProvider serviceDiscoveryProvider)
    {
        return string.IsNullOrEmpty(route.ServiceName) ||
               HaveMatchingServiceDiscoveryProviderRegistered(serviceDiscoveryProvider, route.ServiceName);
    }

    private bool HaveServiceDiscoveryProviderRegistered(FileServiceDiscoveryProvider serviceDiscoveryProvider)
    {
        return serviceDiscoveryProvider == null ||
            string.IsNullOrEmpty(serviceDiscoveryProvider.Type) ||
            HaveMatchingServiceDiscoveryProviderRegistered(serviceDiscoveryProvider, string.Empty);
    }

    private bool HaveMatchingServiceDiscoveryProviderRegistered(FileServiceDiscoveryProvider serviceDiscoveryProvider, string serviceName)
    {
        var config = new ServiceProviderConfigurationCreator()
            .Create(new() { ServiceDiscoveryProvider = serviceDiscoveryProvider });
        var route = new DownstreamRouteBuilder()
            .WithServiceName(serviceName)
            .Build();

        return _serviceDiscoveryFinderDelegates.Any(finder =>
            finder(_provider, config, route)?.Name?.Equals(config.Type, StringComparison.OrdinalIgnoreCase) == true);
    }

    /// <summary>Finds the downstream hosts of the route that refer to an alias which is not defined in the <see cref="FileGlobalConfiguration.DownstreamHosts"/> option.</summary>
    /// <remarks>The hosts of the route are ignored when service discovery is used. An alias without a name, such as <c>{}</c>, is never defined.</remarks>
    /// <param name="route">The route to check.</param>
    /// <param name="globalConfiguration">The global configuration with defined aliases.</param>
    /// <returns>The hosts as they are written in the route, without duplicates.</returns>
    private static IEnumerable<string> UndefinedHostAliasesOf(FileRoute route, FileGlobalConfiguration globalConfiguration)
        => !string.IsNullOrEmpty(route.ServiceName) ? []
            : (route.DownstreamHostAndPorts ?? [])
                .Select(h => h?.Host)
                .Where(host => DownstreamAddressesCreator.TryGetAlias(host, out var alias)
                    && (string.IsNullOrWhiteSpace(alias) || !DownstreamAddressesCreator.TryFindHost(globalConfiguration, alias, out _)))
                .Distinct();

    private static string UndefinedHostAliasesMessage(FileRoute route, FileGlobalConfiguration globalConfiguration)
    {
        const string DownstreamHosts = $"{nameof(FileConfiguration.GlobalConfiguration)}.{nameof(FileGlobalConfiguration.DownstreamHosts)}";
        var undefined = string.Join(", ", UndefinedHostAliasesOf(route, globalConfiguration));
        var defined = string.Join(", ", globalConfiguration?.DownstreamHosts?.Keys ?? []);
        return $"Route '{route.UpstreamPathTemplate}' has undefined downstream host aliases: {undefined}! "
            + (defined.Length > 0 ? $"Aliases defined in {DownstreamHosts}: {defined}." : $"No aliases are defined in {DownstreamHosts}.");
    }

    public async Task<Response<ConfigurationValidationResult>> IsValid(FileConfiguration configuration)
    {
        var validateResult = await ValidateAsync(configuration);

        if (validateResult.IsValid)
        {
            return new OkResponse<ConfigurationValidationResult>(new ConfigurationValidationResult(false));
        }

        var errors = validateResult.Errors.Select(failure => new FileValidationFailedError(failure.ErrorMessage));

        var result = new ConfigurationValidationResult(true, errors.Cast<Error>().ToList());

        return new OkResponse<ConfigurationValidationResult>(result);
    }

    private static bool AllRoutesForAggregateExist(FileAggregateRoute fileAggregateRoute, List<FileRoute> routes)
    {
        var routesForAggregate = routes.Where(r => fileAggregateRoute.RouteKeys.Contains(r.Key));

        return routesForAggregate.Count() == fileAggregateRoute.RouteKeys.Count;
    }

    [GeneratedRegex(@"\{\w+\}", RegexOptions.IgnoreCase | RegexOptions.Singleline, RegexGlobal.DefaultMatchTimeoutMilliseconds, "en-US")]
    private static partial Regex PlaceholderRegex();

    private static bool IsPlaceholderNotDuplicatedIn(string pathTemplate)
    {
        var placeholders = PlaceholderRegex().Matches(pathTemplate)
            .Select(m => m.Value).ToList();
        return placeholders.Count == placeholders.Distinct().Count();
    }

    private static bool DoesNotContainRoutesWithSpecificRequestIdKeys(FileAggregateRoute fileAggregateRoute,
        IEnumerable<FileRoute> routes)
    {
        var routesForAggregate = routes.Where(r => fileAggregateRoute.RouteKeys.Contains(r.Key));

        return routesForAggregate.All(r => string.IsNullOrEmpty(r.RequestIdKey));
    }

    private static bool IsNotDuplicateIn(FileRoute route, IEnumerable<FileRoute> routes)
    {
        var matchingRoutes = routes
            .Where(r => r.UpstreamPathTemplate == route.UpstreamPathTemplate
                        && r.UpstreamHost == route.UpstreamHost
                        && AreTheSame(r.UpstreamHeaderTemplates, route.UpstreamHeaderTemplates))
            .ToArray();

        if (matchingRoutes.Length == 1)
        {
            return true;
        }

        var allowAllVerbs = matchingRoutes.Any(x => x.UpstreamHttpMethod.Count == 0);

        var duplicateAllowAllVerbs = matchingRoutes.Count(x => x.UpstreamHttpMethod.Count == 0) > 1;

        var specificVerbs = matchingRoutes.Any(x => x.UpstreamHttpMethod.Count != 0);

        var duplicateSpecificVerbs = matchingRoutes.SelectMany(x => x.UpstreamHttpMethod).GroupBy(x => x.ToLower()).SelectMany(x => x.Skip(1)).Any();

        if (duplicateAllowAllVerbs || duplicateSpecificVerbs || allowAllVerbs && specificVerbs)
        {
            return false;
        }

        return true;
    }

    private static bool AreTheSame(IDictionary<string, string> upstreamHeaderTemplates, IDictionary<string, string> otherHeaderTemplates)
        => upstreamHeaderTemplates.Count == otherHeaderTemplates.Count &&
            upstreamHeaderTemplates.All(x => otherHeaderTemplates.ContainsKey(x.Key) && otherHeaderTemplates[x.Key] == x.Value);

    private static bool IsNotDuplicateIn(FileRoute route,
        IEnumerable<FileAggregateRoute> aggregateRoutes)
    {
        var duplicate = aggregateRoutes
            .Any(a => a.UpstreamPathTemplate == route.UpstreamPathTemplate
                        && a.UpstreamHost == route.UpstreamHost
                        && route.UpstreamHttpMethod.Select(x => x.ToLower()).Contains("get"));

        return !duplicate;
    }

    private static bool IsNotDuplicateIn(FileAggregateRoute route, IEnumerable<FileAggregateRoute> aggregateRoutes)
    {
        var matchingRoutes = aggregateRoutes
            .Where(r => r.UpstreamPathTemplate == route.UpstreamPathTemplate & r.UpstreamHost == route.UpstreamHost);
        return matchingRoutes.Count() <= 1;
    }
}
