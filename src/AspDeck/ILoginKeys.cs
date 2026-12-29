namespace AspDeck;

/// <summary>
/// Secret keys, each a text of XML.
/// </summary>
// Whoever has one can open and forge what it locks.
public interface ILoginKeys
{
    /// <summary>
    /// All keys, in any order.
    /// </summary>
    Task<string[]> All();

    /// <summary>
    /// Adds a key under its own name.
    /// </summary>
    Task Add(string name, string key);
}
