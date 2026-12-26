using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that turns down a request without the login or the access it needs.
/// </summary>
// It asks for no login in an app without the authentication of ASP.NET.
public sealed class AccessCheck() : IngredientEnvelope(
    new AsIngredient(
        builder => builder.Services.AddAuthorization(),
        Place.Login,
        app =>
        {
            // Without these calls ASP.NET adds both by itself, ahead of the error handling.
            if (
                app.Services
                    .GetRequiredService<IServiceProviderIsService>()
                    .IsService(typeof(IAuthenticationSchemeProvider))
            )
                app.UseAuthentication();
            app.UseAuthorization();
        }
    )
);
