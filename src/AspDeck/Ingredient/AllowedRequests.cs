using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Requests that an app answers even though another website sends them.
/// </summary>
// It only asks the function about a request that the built-in check would refuse, and it turns that check on in every app.
// The app doesn't start if it has a second AllowedRequests.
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
    /// Requests that a synchronous function allows.
    /// </summary>
    public AllowedRequests(Func<HttpContext, bool> allowed) : this(request =>
        Task.FromResult(
            allowed(request)
        )
    )
    { }
}
