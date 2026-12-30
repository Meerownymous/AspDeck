using System.Security.Claims;
using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access for everyone except the user with this name.
/// </summary>
public sealed class UserRefusingAccess(string name) : AccessEnvelope(
    caller => caller.HasClaim(ClaimTypes.Name, name) is false,
    () => false
);
