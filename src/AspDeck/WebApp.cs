using AspDeck.Host;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck;

/// <summary>
/// Web app put together from ingredients in any order.
/// </summary>
// Without an OnError of its own it answers 500 without details to an exception.
public sealed class WebApp(Func<WebApplicationBuilder> builder, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        ConfiguredApp(
            builder(),
            new JoinedIngredient(
                // It surrounds the error handling of the app, and answers if that one fails.
                new OnError(),
                new JoinedIngredient(ingredients),
                // ASP.NET itself chooses a route ahead of any error handling.
                new AsIngredient(Place.OnError, app => app.UseRouting())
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

    private static WebApplication ConfiguredApp(WebApplicationBuilder builder, IIngredient ingredient)
    {
        // In development ASP.NET throws at a value it cannot read, where it answers 400 elsewhere.
        builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
        ingredient.Configure(builder);
        var app = builder.Build();
        // The enum declares the places in the order of a request.
        foreach (var place in Enum.GetValues<Place>())
            ingredient.Configure(app, place);
        return app;
    }
}
