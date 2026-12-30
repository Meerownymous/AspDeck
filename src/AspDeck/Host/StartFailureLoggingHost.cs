using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AspDeck.Host;

/// <summary>
/// Host made of an ingredient that logs the reason if it can't be put together.
/// </summary>
// If the log fails too, it prints the reason to the error output. It maps the routes before the ingredient and checks them
// after it.
public sealed class StartFailureLoggingHost(Func<WebApplicationBuilder> builder, IIngredient ingredient) : HostEnvelope(
    () =>
        ConfiguredApp(
            builder(),
            new JoinedIngredient(
                new RouteMap(),
                ingredient,
                new RouteCheck()
            )
        )
)
{
    private static WebApplication ConfiguredApp(WebApplicationBuilder builder, IIngredient ingredient)
    {
        var app = BuiltApp(builder, ingredient);
        try
        {
            foreach (var place in Enum.GetValues<Place>())
                ingredient.Configure(app, place);
        }
        catch (Exception exception)
        {
            LogOrPrint(
                exception,
                () =>
                {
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
            Console.Error.WriteLine($"The app does not start. {exception}");
            Console.Error.WriteLine($"Its log failed too. {logFailure}");
        }
    }
}
