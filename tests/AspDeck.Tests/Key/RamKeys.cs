using System.Collections.Concurrent;
using AspDeck.Key;

namespace AspDeck.Tests.Key;

/// <summary>
/// Keys in memory.
/// </summary>
public sealed class RamKeys(ConcurrentDictionary<string, string> keys) : KeysEnvelope(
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
    public RamKeys() : this(new ConcurrentDictionary<string, string>())
    { }
}
