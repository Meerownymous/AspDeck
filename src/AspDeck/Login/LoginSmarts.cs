using Microsoft.AspNetCore.Authorization;

namespace AspDeck.Login;

/// <summary>
/// Smarts for a login.
/// </summary>
public static class LoginSmarts
{
    /// <summary>
    /// Policy that lets in callers of this login alone.
    /// </summary>
    public static AuthorizationPolicy Policy(this ILogin login) =>
        new AuthorizationPolicyBuilder(login.Schemes())
            // An [Authorize] of the route may let another login of the app join.
            .RequireAssertion(context => login.Knows(context.User))
            .Build();
}
