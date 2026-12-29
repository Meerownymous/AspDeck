namespace AspDeck.LoginKey;

/// <summary>
/// Keys that are made of the given functions.
/// </summary>
public abstract class LoginKeysEnvelope(Func<Task<string[]>> all, Func<string, string, Task> add) : ILoginKeys
{
    /// <summary>
    /// Keys that behave as the given object.
    /// </summary>
    public LoginKeysEnvelope(ILoginKeys inner) : this(inner.All, inner.Add)
    { }

    public Task<string[]> All() => all();

    public Task Add(string name, string key) => add(name, key);
}
