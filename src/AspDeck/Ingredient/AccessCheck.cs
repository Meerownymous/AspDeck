using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that refuses a request without the login or the access it needs.
/// </summary>
public sealed class AccessCheck() : IngredientEnvelope(
    new AsIngredient(
        builder => builder.Services.AddAuthorization(),
        Place.Login,
        AddCheckBehindErrors
    )
)
{
    private static void AddCheckBehindErrors(WebApplication app)
    {
        if (app.Services
                .GetRequiredService<IServiceProviderIsService>()
                .IsService(typeof(IAuthenticationSchemeProvider))
        )
            app.UseAuthentication();
        app.UseAuthorization();
    }
}
