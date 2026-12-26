using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that turns down a request its route is closed for.
/// </summary>
// It does nothing in an app without the authentication and authorization of ASP.NET.
public sealed class LoginCheck() : IngredientEnvelope(
    new AsIngredient(
        Place.Login,
        app =>
        {
            // ASP.NET adds each of them ahead of the error handling, unless an app does it by itself.
            var services = app.Services.GetRequiredService<IServiceProviderIsService>();
            if (services.IsService(typeof(IAuthenticationSchemeProvider)))
                app.UseAuthentication();
            if (services.IsService(typeof(IAuthorizationHandlerProvider)))
                app.UseAuthorization();
        }
    )
);
