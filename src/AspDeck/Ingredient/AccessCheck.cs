using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that turns down a request without the login or the access it needs.
/// </summary>
// It does nothing in an app without the authentication and authorization of ASP.NET.
public sealed class AccessCheck() : IngredientEnvelope(
    new AsIngredient(
        Place.Login,
        app =>
        {
            // Without these calls ASP.NET adds both by itself, ahead of the error handling.
            var services = app.Services.GetRequiredService<IServiceProviderIsService>();
            if (services.IsService(typeof(IAuthenticationSchemeProvider)))
                app.UseAuthentication();
            if (services.IsService(typeof(IAuthorizationHandlerProvider)))
                app.UseAuthorization();
        }
    )
);
