namespace AspDeck.OpenId;

/// <summary>
/// Smarts that name the claim with the roles of a user.
/// </summary>
public static class RolesFromSmarts
{
    /// <summary>
    /// Login at a provider that takes the roles of a user from the named claim.
    /// </summary>
    public static ILogin RolesFrom(this ILogin login, string claim) => new RolesFromClaimLogin(login, claim);
}
