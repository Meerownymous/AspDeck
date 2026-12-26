using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that throws if the log of an app has no target that writes.
/// </summary>
// It prints a warning if a level turns the log off.
public sealed class RequiredLog() : IngredientEnvelope(
    new AsIngredient(
        Place.Address,
        app =>
        {
            RefuseSilence(app);
            WarnOfLevel(app);
        }
    )
)
{
    private const string CATEGORY = "AspDeck.WebApp";

    private static void RefuseSilence(WebApplication app)
    {
        // A provider asked by itself knows nothing of the levels in the settings.
        if (
            app.Services
                .GetServices<ILoggerProvider>()
                .Any(provider =>
                    provider.CreateLogger(CATEGORY)
                        .IsEnabled(LogLevel.Critical)
                ) is false
        )
            throw new InvalidOperationException(
                $"The log of the app has no target that writes in the environment {app.Environment.EnvironmentName}. "
                + "Add a Log with one, such as a ConsoleTarget."
            );
    }

    private static void WarnOfLevel(WebApplication app)
    {
        if (
            app.Services
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger(CATEGORY)
                .IsEnabled(LogLevel.Critical) is false
        )
            Console.Error.WriteLine(
                $"The log is turned off for {CATEGORY}, such as by a LogLevel of None in the settings "
                + $"of the environment {app.Environment.EnvironmentName}."
            );
    }
}
