using System.Security.Claims;
using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access for everyone but the user with this name.
/// </summary>
public sealed class UserRefusingAccess(string name) : AccessEnvelope(
    caller => caller.HasClaim(ClaimTypes.Name, name) is false,
    () => false
);
