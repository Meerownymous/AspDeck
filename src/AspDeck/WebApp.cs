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
// It logs an exception that an ingredient throws at its place.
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
        // In development ASP.NET throws at a value it cannot read, where it answers 400 elsewhere.
        builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
        ingredient.Configure(builder);
        var app = builder.Build();
        try
        {
            // The enum declares the places in the order of a request.
            foreach (var place in Enum.GetValues<Place>())
                ingredient.Configure(app, place);
        }
        catch (Exception exception)
        {
            LogFailedStart(app, exception);
            throw;
        }
        return app;
    }

    private static void LogFailedStart(WebApplication app, Exception exception)
    {
        try
        {
            // A target may hold lines back until the app is disposed.
            using IHost failedApp = app;
            app.Logger.LogCritical(exception, "The app does not start.");
        }
        catch (Exception)
        {
            // A target that fails too would hide why the app does not start.
        }
    }
}
