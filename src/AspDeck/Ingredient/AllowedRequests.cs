using AspDeck.Request;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that limits an app to the requests a rule allows.
/// </summary>
// It takes the place of the built-in SameOriginRule.
// An app does not start with a second one.
public sealed class AllowedRequests(IRequestRule rule) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "request rule",
        nameof(AllowedRequests),
        new AsIngredient(builder => builder.Services.AddSingleton(rule))
    )
)
{
    /// <summary>
    /// Requests that a function allows.
    /// </summary>
    public AllowedRequests(Func<HttpContext, Task<bool>> allows) : this(new AsRequestRule(allows))
    { }

    /// <summary>
    /// Requests that a function allows at once.
    /// </summary>
    public AllowedRequests(Func<HttpContext, bool> allows) : this(new AsRequestRule(allows))
    { }
}
