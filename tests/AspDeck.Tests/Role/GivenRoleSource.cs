using AspDeck.Role;

namespace AspDeck.Tests.Role;

/// <summary>
/// Role source that behaves as the given one.
/// </summary>
public sealed class GivenRoleSource(IRoleSource inner) : RoleSourceEnvelope(inner);
