using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Log;

/// <summary>
/// Log of an app.
/// </summary>
public sealed class Logging : IngredientEnvelope
{
    /// <summary>
    /// Log of an app, written by the given logger.
    /// </summary>
    public Logging(ILogger logger) : this(configuredBuilder: builder =>
    {
        builder.Services.AddSingleton(logger);
        return builder;
    })
    { }

    /// <summary>
    /// Log of an app, set up by a function.
    /// </summary>
    public Logging(Func<ILoggingBuilder, ILoggingBuilder> configuredLogging) : base(
        new AsIngredient(builder =>
        {
            _ = configuredLogging(builder.Logging);
            return builder;
        })
    )
    { }
    
    private Logging(Func<WebApplicationBuilder, WebApplicationBuilder> configuredBuilder) : base(
        new AsIngredient(configuredBuilder)    
    )
    { }
}