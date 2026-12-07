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
    }
}
