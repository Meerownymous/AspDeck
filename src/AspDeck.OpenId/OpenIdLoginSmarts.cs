namespace AspDeck.OpenId;

/// <summary>
/// Smarts that set an option of a login through a provider.
/// </summary>
public static class OpenIdLoginSmarts
{
    /// <summary>
    /// Login through a provider that reads the roles of a user from the given claim.
    /// </summary>
    public static OpenIdLogin RolesFrom(this OpenIdLogin login, string claim) =>
        new OpenIdLogin(login, new RolesClaim(claim));
}
