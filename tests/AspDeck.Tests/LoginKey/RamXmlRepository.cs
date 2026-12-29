using System.Collections.Concurrent;
using AspDeck.LoginKey;

namespace AspDeck.Tests.LoginKey;

/// <summary>
/// XML repository in memory.
/// </summary>
public sealed class RamXmlRepository(ConcurrentDictionary<string, string> texts) : XmlRepositoryEnvelope(
    () => texts.Values.ToArray(),
    (name, text) => texts[name] = text
)
{
    /// <summary>
    /// Empty XML repository.
    /// </summary>
    public RamXmlRepository() : this(new ConcurrentDictionary<string, string>())
    { }
}
