using AspDeck.Host;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;

namespace AspDeck;

/// <summary>
/// Web app put together from ingredients in any order.
/// </summary>
// Without an OnError of its own it answers 500 without details to an exception.
// It answers 400 to JSON that lacks a value, and names the values.
// It does not start if its log has no target that writes. It prints a warning if a level turns the log off.
// It logs why it does not start, or prints it to the error output if the log fails too.
public sealed class WebApp(Func<WebApplicationBuilder> builder, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new StartFailureLoggingHost(
            builder,
            new JoinedIngredient(
                // It stands ahead of the app, so it answers if an OnError of the app fails.
                new FallbackOnError(),
                // It stands ahead of the app, so a Json of the app has the last word.
                new StrictJson(),
                new JoinedIngredient(ingredients),
                // It stands behind the app, so an OnError of the app covers it.
                new RouteChoice(),
                new AccessCheck(),
                new RequiredLog()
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
}
