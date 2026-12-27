using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access for callers whose first claim has this value.
/// </summary>
// It throws for a caller without claims.
public sealed class FirstClaimAccess(string value) : AccessEnvelope(
    caller => caller.Claims.First().Value == value
);
