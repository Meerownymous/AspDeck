using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Logging.Debug;
using Microsoft.Extensions.Logging.EventLog;
using Microsoft.Extensions.Logging.EventSource;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that sends the log of an app to the given targets in place of those of ASP.NET.
/// </summary>
// It throws as it is configured if no target writes even a critical line, or if the app has another Log.
public sealed class Log(params IFeature<ILoggingBuilder>[] targets) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "log",
        nameof(Log),
        new JoinedIngredient(
            new AsIngredient(
                builder =>
                {
                    // The targets of a first Log stay, so they too hold why an app with two does not start.
                    if (builder.Host.Properties.TryAdd(nameof(Log), true))
                        RemoveAspNetTargets(builder.Services);
                },
                Place.Address,
                RefuseSilence
            ),
            // Joined, the other targets still hold the reason if one fails.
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

    private static void RefuseSilence(WebApplication app)
    {
        if (
            app.Services
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("AspDeck.WebApp")
                .IsEnabled(LogLevel.Critical) is false
        )
            throw new InvalidOperationException(
                $"The Log has no target that writes in the environment {app.Environment.EnvironmentName}. "
                + "Give it one, such as a ConsoleTarget, and look for a LogLevel of None in the settings."
            );
    }
}
