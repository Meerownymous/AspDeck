namespace AspDeck.Key;

/// <summary>
/// Keys that are made of the given functions.
/// </summary>
public abstract class KeysEnvelope(Func<Task<string[]>> all, Func<string, string, Task> add) : IKeys
{
    /// <summary>
    /// Keys that behave as the given object.
    /// </summary>
    public KeysEnvelope(IKeys inner) : this(inner.All, inner.Add)
    { }

    public Task<string[]> All() => all();

    public Task Add(string name, string key) => add(name, key);
}
