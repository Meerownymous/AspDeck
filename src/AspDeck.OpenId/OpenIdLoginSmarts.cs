namespace AspDeck.OpenId;

/// <summary>
/// Smarts that set an option of a login at a provider.
/// </summary>
public static class OpenIdLoginSmarts
{
    /// <summary>
    /// Login at a provider that takes the roles of a user from the named claim.
    /// </summary>
    public static OpenIdLogin RolesFrom(this OpenIdLogin login, string claim) =>
        new OpenIdLogin(login, new RolesClaim(claim));
}
