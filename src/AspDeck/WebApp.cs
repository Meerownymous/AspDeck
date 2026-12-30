using AspDeck.Host;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;

namespace AspDeck;

/// <summary>
/// Web app made of ingredients, in any order.
/// </summary>
// If you don't add an OnError, it answers an exception with 500 and no details. If JSON lacks a value, it answers 400 and
// names the missing values. If a value breaks a rule of its record, such as a Range, it answers 400. With a login by cookie
// or Basic Auth, it answers 403 to a change that a browser sends for another website. It does not start if its log has no
// target that writes. It prints a warning if a level turns the log off. It logs each StartWarning as soon as it listens.
// With a StopAtWarnings, it stops there instead. It logs why it does not start, or prints the reason to the error output if
// the log fails too.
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
