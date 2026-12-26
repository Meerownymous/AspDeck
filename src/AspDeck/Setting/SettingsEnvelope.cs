namespace AspDeck.Setting;

/// <summary>
/// Settings that behave as the given ones.
/// </summary>
public abstract class SettingsEnvelope(ISettings inner) : ISettings
{
    public string Value(string name) => inner.Value(name);

    public T Value<T>(string name) where T : IParsable<T> => inner.Value<T>(name);

    public T Value<T>(string name, T fallback) where T : IParsable<T> => inner.Value(name, fallback);

    public T[] Values<T>(string name) where T : IParsable<T> => inner.Values<T>(name);

    public IReadOnlyDictionary<string, T> ValueMap<T>(string name) where T : IParsable<T> => inner.ValueMap<T>(name);
}
