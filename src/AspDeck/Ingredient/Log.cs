using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Logging.Debug;
using Microsoft.Extensions.Logging.EventLog;
using Microsoft.Extensions.Logging.EventSource;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that sends the log of an app to the given targets instead of the ASP.NET ones.
/// </summary>
// It throws during configuration if the app has another one.
public sealed class Log(params IFeature<ILoggingBuilder>[] targets) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "log",
        nameof(Log),
        new JoinedIngredient(
            new AsIngredient(builder =>
            {
                if (builder.Host.Properties.TryAdd(nameof(Log), true))
                    RemoveAspNetTargets(builder.Services);
            }),
            new JoinedIngredient(
                targets
                    .Select(target =>
                        new AsIngredient(builder => target.Configure(builder.Logging, builder.Environment))
                    ).ToArray<IIngredient>()
            )
        )
    )
)
{
    private static void RemoveAspNetTargets(IServiceCollection services)
    {
        Type?[] providers =
        [
            typeof(ConsoleLoggerProvider),
            typeof(DebugLoggerProvider),
            typeof(EventSourceLoggerProvider),
            typeof(EventLogLoggerProvider)
        ];
        foreach (
            var service in
            services
                .Where(service => service.ServiceType == typeof(ILoggerProvider))
                .Where(service => providers.Contains(service.ImplementationType))
                .ToArray()
        )
            services.Remove(service);
    }
}
