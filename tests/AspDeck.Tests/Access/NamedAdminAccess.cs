using System.Security.Claims;
using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access for the user with this name, but only if they are also an admin.
/// </summary>
public sealed class NamedAdminAccess(string userName) : AccessEnvelope(
    caller => caller.HasClaim(ClaimTypes.Name, userName) && caller.IsInRole("admin"),
    () => true,
    () => true
);
