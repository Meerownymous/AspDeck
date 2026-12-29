using System.Collections.Concurrent;
using AspDeck.LoginKey;

namespace AspDeck.Tests.LoginKey;

/// <summary>
/// Keys in memory.
/// </summary>
public sealed class RamLoginKeys(ConcurrentDictionary<string, string> keys) : LoginKeysEnvelope(
    async () =>
    {
        await Task.Yield();
        return keys.Values.ToArray();
    },
    async (name, key) =>
    {
        await Task.Yield();
        keys[name] = key;
    }
)
{
    /// <summary>
    /// No keys at first.
    /// </summary>
    public RamLoginKeys() : this(new ConcurrentDictionary<string, string>())
    { }
}
