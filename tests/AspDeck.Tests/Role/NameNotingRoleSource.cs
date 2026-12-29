using System.Collections.Concurrent;
using AspDeck.Role;

namespace AspDeck.Tests.Role;

/// <summary>
/// Role source that notes the name of each user it is asked about.
/// </summary>
public sealed class NameNotingRoleSource(ConcurrentQueue<string> names, params string[] roles) : RoleSourceEnvelope(
    new AsRoleSource(user =>
        {
            names.Enqueue(user.Name);
            return roles;
        }
    )
);
