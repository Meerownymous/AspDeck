using AspDeck.Pipe;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient made of a pipe for the builder and one for the app.
/// </summary>
public sealed class AsIngredient(IPipe<WebApplicationBuilder> builderPipe, IPipe<WebApplication> appPipe) : IIngredient
{
    /// <summary>
    /// Ingredient made of a function for the builder and one for the app.
    /// </summary>
    public AsIngredient(
        Func<WebApplicationBuilder,WebApplicationBuilder> configuredBuilder,
        Func<WebApplication,WebApplication> configuredApp
    ) : this(
        new AsPipe<WebApplicationBuilder>(configuredBuilder),
        new AsPipe<WebApplication>(configuredApp)
    )
    { }
    
    /// <summary>
    /// Ingredient that changes the builder alone, by a pipe.
    /// </summary>
    public AsIngredient(IPipe<WebApplicationBuilder> builderPipe) : this(
        builderPipe,
        new EmptyPipe<WebApplication>()
    )
    { }
    
    /// <summary>
    /// Ingredient that changes the builder alone, by a function.
    /// </summary>
    public AsIngredient(Func<WebApplicationBuilder,WebApplicationBuilder> configuredBuilder) : this(
        new AsPipe<WebApplicationBuilder>(configuredBuilder)
    )
    { }
    
    /// <summary>
    /// Ingredient that changes the app alone, by a pipe.
    /// </summary>
    public AsIngredient(IPipe<WebApplication> appPipe) : this(
        new EmptyPipe<WebApplicationBuilder>(),
        appPipe
    )
    { }
    
    /// <summary>
    /// Ingredient that changes the app alone, by a function.
    /// </summary>
    public AsIngredient(Func<WebApplication,WebApplication> configuredApp) : this(
        new EmptyPipe<WebApplicationBuilder>(),
        new AsPipe<WebApplication>(configuredApp)
    )
    { }
    
    public WebApplicationBuilder Configured(WebApplicationBuilder builder) => builderPipe.Yield(builder);
    public WebApplication Configured(WebApplication app) => appPipe.Yield(app);
}