using AspDeck.Feature;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace AspDeck.OpenId;

/// <summary>
/// Feature that says which claim contains the roles of a user.
/// </summary>
// If the name is empty, it throws when the app starts.
public sealed class RolesClaim(string name) : FeatureEnvelope<OpenIdConnectOptions>(
    (options, _) => options.TokenValidationParameters.RoleClaimType = NonEmptyOrThrow(name)
)
{
    private static string NonEmptyOrThrow(string name) =>
        string.IsNullOrWhiteSpace(name)
            ? throw new InvalidOperationException("The claim with the roles of an OpenIdLogin has an empty name.")
            : name;
}
