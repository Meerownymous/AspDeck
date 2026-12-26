using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Claims transformation that throws at every login.
/// </summary>
public sealed class FailingClaimsTransformation : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal) =>
        throw new InvalidOperationException("sold out");
}
