using AspDeck.Host;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;

namespace AspDeck;

/// <summary>
/// Web app put together from ingredients in any order.
/// </summary>
// Without an OnError of its own it answers 500 without details to an exception.
// It answers 400 to JSON that lacks a value, and names the values.
// It answers 400 to a value that breaks a rule of its record, such as a Range.
// With a login by cookie or Basic Auth it answers 403 to a change that a browser sends for another website.
// It does not start if its log has no target that writes. It prints a warning if a level turns the log off.
// It logs each StartWarning as soon as it listens. Beside a StopAtWarnings it stops there instead.
// It logs why it does not start, or prints it to the error output if the log fails too.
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
