using AspDeck.Host;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;

namespace AspDeck;

/// <summary>
/// Web app put together from ingredients, on a builder made by a function.
/// </summary>
public sealed class WebApp(Func<WebApplicationBuilder> builder, params IIngredient[] ingredients) : HostEnvelope(
    new AsHost(() =>
    {
        var joinedIngredient = new JoinedIngredient(ingredients);
        return joinedIngredient.Configured(
            joinedIngredient.Configured(builder()).Build()
        );
    }))
{
    /// <summary>
    /// Web app on a standard builder.
    /// </summary>
    public WebApp(
        params IIngredient[] ingredients
    ) : this(() => WebApplication.CreateBuilder([]), ingredients)
    { }
    
    /// <summary>
    /// Web app on the given builder.
    /// </summary>
    public WebApp(
        WebApplicationBuilder builder,
        params IIngredient[] ingredients
    ) : this(() => builder, ingredients)
    { }
        
    /// <summary>
    /// Web app made of pipes, on a builder made by a function.
    /// </summary>
    public WebApp(
        Func<WebApplicationBuilder> builder,
        IPipe<WebApplicationBuilder> builderPipe, 
        IPipe<WebApplication> appPipe
    ) : this(
        builder,
        new AsIngredient(builderPipe, appPipe)
    )
    { }
        
    /// <summary>
    /// Web app made of pipes, on the given builder.
    /// </summary>
    public WebApp(
        WebApplicationBuilder builder,
        IPipe<WebApplicationBuilder> builderPipe, 
        IPipe<WebApplication> appPipe
    ) : this(
        () => builder,
        new AsIngredient(builderPipe, appPipe)
    )
    { }
    
    /// <summary>
    /// Web app made of pipes, on a standard builder.
    /// </summary>
    public WebApp(
        IPipe<WebApplicationBuilder> builderPipe, 
        IPipe<WebApplication> appPipe
    ) : this(
        () => WebApplication.CreateBuilder([]),
        builderPipe,
        appPipe
    )
    { }
}