using System.Security.Claims;
using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access for the user with this name if they are an admin too.
/// </summary>
public sealed class NamedAdminAccess(string userName) : AccessEnvelope(
    caller => caller.HasClaim(ClaimTypes.Name, userName) && caller.IsInRole("admin"),
    () => true,
    () => true
);
