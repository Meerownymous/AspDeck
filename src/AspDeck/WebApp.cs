using AspDeck.Host;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;

namespace AspDeck;

/// <summary>
/// Web app made of ingredients, in any order.
/// </summary>
// It logs the reason if it doesn't start.
public sealed class WebApp(Func<WebApplicationBuilder> builder, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new StartFailureLoggingHost(
            builder,
            new JoinedIngredient(
                new FallbackOnError(),
                new StrictJson(),
                new ParameterValidation(),
                new JoinedIngredient(ingredients),
                new RouteChoice(),
                new LimitCheck(),
                new AccessCheck(),
                new RequestCheck(),
                new RequiredLog(),
                new StartWarningsReport(),
                new LogRedaction()
            )
        )
)
{
    /// <summary>
    /// Web app with a standard builder.
    /// </summary>
    public WebApp(params IIngredient[] ingredients) : this(() => WebApplication.CreateBuilder([]), ingredients)
    { }

    /// <summary>
    /// Web app with the given builder.
    /// </summary>
    public WebApp(WebApplicationBuilder builder, params IIngredient[] ingredients) : this(() => builder, ingredients)
    { }
}
