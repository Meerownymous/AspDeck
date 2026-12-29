using AspDeck.Login;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace AspDeck.OpenId;

/// <summary>
/// Login at a provider that takes the roles of a user from the named claim.
/// </summary>
// An app with one around another kind of login does not start.
public sealed class RolesFromClaimLogin(ILogin inner, string claim) : LoginEnvelope(
    new FeaturedLogin<OpenIdConnectOptions>(nameof(RolesFromSmarts.RolesFrom), inner, new RolesClaim(claim))
);
