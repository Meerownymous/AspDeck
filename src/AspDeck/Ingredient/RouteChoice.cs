using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that chooses the route of a request inside the error handling.
/// </summary>
// An app with the authorization of ASP.NET keeps the choice of ASP.NET, ahead of the error handling.
public sealed class RouteChoice() : IngredientEnvelope(
    new AsIngredient(
        Place.OnError,
        app =>
        {
            if (
                app.Services
                    .GetRequiredService<IServiceProviderIsService>()
                    .IsService(typeof(IAuthorizationHandlerProvider)) is false
            )
                app.UseRouting();
        }
    )
);
