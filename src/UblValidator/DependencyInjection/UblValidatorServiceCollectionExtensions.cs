using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UblValidator;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers UblValidator.Net in a service container.</summary>
public static class UblValidatorServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="UblDocumentValidator"/> as a singleton. It uses the container's logging when there is
    /// one.
    /// </summary>
    /// <example>
    /// <code>
    /// builder.Services.AddUblValidator(o => o
    ///     .WarmupOnStartup(RuleSet.GibEFatura, RuleSet.GibEArsiv)
    ///     .AddSchematronFile("company", "rules/company.sch"));
    /// </code>
    /// </example>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">
    /// Optional: rule sets to compile at startup (<see cref="UblValidatorOptions.WarmupOnStartup"/>) and your own
    /// rule files (<see cref="UblValidatorOptions.AddSchematronFile"/>). Without it, rule sets are compiled on
    /// first use.
    /// </param>
    /// <returns>The service collection, to chain calls.</returns>
    /// <exception cref="ArgumentException">A rule set with the same name was registered by an earlier call.</exception>
    public static IServiceCollection AddUblValidator(
        this IServiceCollection services,
        Action<UblValidatorOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        var options = new UblValidatorOptions();
        configure?.Invoke(options);

        services.TryAddSingleton<UblDocumentValidator>();

        foreach (var (name, ruleSet) in options.SchematronFiles)
        {
            if (services.Any(d => d.IsKeyedService && d.ServiceType == typeof(RuleSet) && Equals(d.ServiceKey, name)))
            {
                throw new ArgumentException($"A rule set named '{name}' is already registered.", nameof(configure));
            }
            services.AddKeyedSingleton(name, ruleSet);
        }

        if (options.RuleSetsToWarmUp.Count > 0)
        {
            var ruleSets = options.RuleSetsToWarmUp.ToArray();
            services.AddSingleton<IHostedService>(provider =>
                new RuleSetWarmup(ruleSets, provider.GetService<ILogger<UblDocumentValidator>>()));
        }

        return services;
    }
}
