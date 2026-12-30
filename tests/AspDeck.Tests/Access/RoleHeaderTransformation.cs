using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Access;

/// <summary>
/// Claims transformation that gives every caller who is logged in the role from the header Role.
/// </summary>
public sealed class RoleHeaderTransformation(IHttpContextAccessor accessor) : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal) =>
        Task.FromResult(
            new ClaimsPrincipal(
                [
                    .. principal.Identities,
                    new ClaimsIdentity([new Claim(ClaimTypes.Role, $"{accessor.HttpContext?.Request.Headers["Role"]}")])
                ]
            )
        );
}
