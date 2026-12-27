using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access that never answers whether it allows a caller.
/// </summary>
public sealed class SilentAccess() : AccessEnvelope(_ =>
    new TaskCompletionSource<bool>().Task
);
