using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace AspDeck.Tests.Access;

/// <summary>
/// Claims transformation that gives each caller with a login this role.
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
