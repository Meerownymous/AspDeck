using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access that refuses everyone after a pause.
/// </summary>
public sealed class LateRefusingAccess() : AccessEnvelope(
    async _ =>
    {
        await Task.Yield();
        return false;
    }
);
