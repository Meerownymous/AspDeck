using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace AspDeck.Tests.Access;

/// <summary>
/// Claims transformation that gives this role to every caller who is logged in.
/// </summary>
public sealed class RoleGivingTransformation(string role) : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal) =>
        Task.FromResult(
            new ClaimsPrincipal(
                [
                    .. principal.Identities,
                    new ClaimsIdentity([new Claim(ClaimTypes.Role, role)])
                ]
            )
        );
}
