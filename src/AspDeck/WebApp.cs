using AspDeck.Host;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AspDeck;

/// <summary>
/// Web app put together from ingredients in any order.
/// </summary>
// Without an OnError of its own it answers 500 without details to an exception.
// It answers 400 to JSON that lacks a value, and names the values.
// It logs why it does not start, or prints it to the error output if the log fails too.
public sealed class WebApp(Func<WebApplicationBuilder> builder, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        ConfiguredApp(
            builder(),
            new JoinedIngredient(
                // It surrounds the error handling of the app, and answers if that one fails.
                // It leaves the purpose of an OnError free, for the app may bring one of its own.
                new AsIngredient(
                    Place.OnError,
                    app =>
                        new OnError()
                            .Configure(app, Place.OnError)
                ),
                // It stands ahead of the app, so a Json of the app has the last word.
                new StrictJson(),
                new JoinedIngredient(ingredients),
                new AsIngredient(Place.OnError, ChooseRoute)
            )
        )
)
{
    /// <summary>
    /// Web app on a standard builder.
    /// </summary>
    public WebApp(params IIngredient[] ingredients) : this(() => WebApplication.CreateBuilder([]), ingredients)
    { }

    /// <summary>
    /// Web app on the given builder.
    /// </summary>
    public WebApp(WebApplicationBuilder builder, params IIngredient[] ingredients) : this(() => builder, ingredients)
    { }

    private static void ChooseRoute(WebApplication app)
    {
        // ASP.NET itself chooses a route ahead of any error handling. Its own authorization needs that order.
        if (
            app.Services
                .GetRequiredService<IServiceProviderIsService>()
                .IsService(typeof(IAuthorizationHandlerProvider)) is false
        )
            app.UseRouting();
    }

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
                    LogFailedStart(app.Services, exception);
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
            // In development ASP.NET throws at a value it cannot read, where it answers 400 elsewhere.
            builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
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
                    LogFailedStart(services, exception);
                }
            );
            throw;
        }
    }

    private static void LogFailedStart(IServiceProvider services, Exception exception)
    {
        if (
            services.GetServices<ILoggerProvider>()
                .Any() is false
        )
            throw new InvalidOperationException("The log has no target.");
        services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("AspDeck.WebApp")
            .LogCritical(exception, "The app does not start.");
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
