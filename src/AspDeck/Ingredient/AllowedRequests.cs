using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Requests that an app answers although another website sends them.
/// </summary>
// It asks the function only about a request that the built-in check would refuse, and turns that check on in any app.
// An app does not start with a second one.
public sealed class AllowedRequests(Func<HttpContext, Task<bool>> allowed) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "allowed requests",
        nameof(AllowedRequests),
        new AsIngredient(builder =>
            builder.Services.AddKeyedSingleton<Func<HttpContext, Task<bool>>>(typeof(AllowedRequests), allowed)
        )
    )
)
{
    /// <summary>
    /// Requests that a function allows at once.
    /// </summary>
    public AllowedRequests(Func<HttpContext, bool> allowed) : this(request =>
        Task.FromResult(
            allowed(request)
        )
    )
    { }
}
