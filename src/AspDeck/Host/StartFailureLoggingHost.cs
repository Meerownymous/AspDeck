using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AspDeck.Host;

/// <summary>
/// Host made of an ingredient, that logs why it cannot be put together.
/// </summary>
// It prints the reason to the error output if the log fails too.
public sealed class StartFailureLoggingHost(Func<WebApplicationBuilder> builder, IIngredient ingredient) : HostEnvelope(
    () => ConfiguredApp(builder(), ingredient)
)
{
    private static WebApplication ConfiguredApp(WebApplicationBuilder builder, IIngredient ingredient)
    {
        var app = BuiltApp(builder, ingredient);
        try
        {
            // The enum declares the places in the order of a request.
            foreach (var place in Enum.GetValues<Place>())
                ingredient.Configure(app, place);
        }
        catch (Exception exception)
        {
            LogOrPrint(
                exception,
                () =>
                {
                    // A target may hold lines back until the app is disposed.
                    using IHost failedApp = app;
                    LogFailure(app.Services, exception);
                }
            );
            throw;
        }
        return app;
    }

    private static WebApplication BuiltApp(WebApplicationBuilder builder, IIngredient ingredient)
    {
        try
        {
            ingredient.Configure(builder);
            return builder.Build();
        }
        catch (Exception exception)
        {
            LogOrPrint(
                exception,
                () =>
                {
                    // There is no app yet, but its log is among the services.
                    using var services = builder.Services.BuildServiceProvider();
                    LogFailure(services, exception);
                }
            );
            throw;
        }
    }

    private static void LogFailure(IServiceProvider services, Exception exception)
    {
        var logger =
            services.GetRequiredService<ILoggerFactory>()
                .CreateLogger("AspDeck.WebApp");
        if (logger.IsEnabled(LogLevel.Critical) is false)
            throw new InvalidOperationException("The log writes no critical line.");
        logger.LogCritical(exception, "The app does not start.");
    }

    private static void LogOrPrint(Exception exception, Action log)
    {
        try
        {
            log();
        }
        catch (Exception logFailure)
        {
            // The error output is the last place left. The caller throws the exception itself.
            Console.Error.WriteLine($"The app does not start. {exception}");
            Console.Error.WriteLine($"Its log failed too. {logFailure}");
        }
    }
}
