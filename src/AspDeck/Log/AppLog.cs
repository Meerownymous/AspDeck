using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Log;

/// <summary>
/// Log of an app.
/// </summary>
public sealed class AppLog : IngredientEnvelope
{
    /// <summary>
    /// Logger an app offers as a service.
    /// </summary>
    public AppLog(ILogger logger) : this(configuredBuilder: builder =>
    {
        builder.Services.AddSingleton(logger);
        return builder;
    })
    { }

    /// <summary>
    /// Log of an app, set up by a function.
    /// </summary>
    public AppLog(Func<ILoggingBuilder, ILoggingBuilder> configuredLogging) : base(
        new AsIngredient(builder =>
        {
            _ = configuredLogging(builder.Logging);
            return builder;
        })
    )
    { }
    
    private AppLog(Func<WebApplicationBuilder, WebApplicationBuilder> configuredBuilder) : base(
        new AsIngredient(configuredBuilder)    
    )
    { }
}