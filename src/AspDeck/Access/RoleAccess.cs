namespace AspDeck.Access;

/// <summary>
/// Access for users with at least one of the given roles.
/// </summary>
public sealed class RoleAccess(params string[] roles) : AccessEnvelope(
    caller => roles.Any(caller.IsInRole),
    () => true,
    () => true
);
