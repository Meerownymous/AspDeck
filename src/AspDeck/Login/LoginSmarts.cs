using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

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
        new(
            // An [Authorize] of the route may let another login of the app join.
            [new AssertionRequirement(context => login.Knows(context.User))],
            login.Schemes()
        );
}
