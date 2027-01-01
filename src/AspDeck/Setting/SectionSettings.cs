namespace AspDeck.Setting;

/// <summary>
/// Settings below one name, so you only ask for the rest of each name.
/// </summary>
public sealed class SectionSettings(string section, ISettings inner) : ISettings
{
    public string Value(string name) => inner.Value($"{section}:{name}");

    public T Value<T>(string name) where T : IParsable<T> => inner.Value<T>($"{section}:{name}");

    public T Value<T>(string name, T fallback) where T : IParsable<T> => inner.Value($"{section}:{name}", fallback);

    public T[] Values<T>(string name) where T : IParsable<T> => inner.Values<T>($"{section}:{name}");

    public IReadOnlyDictionary<string, T> ValueMap<T>(string name) where T : IParsable<T> =>
        inner.ValueMap<T>($"{section}:{name}");
}

/// <summary>
/// Smarts that narrow settings to a section.
/// </summary>
public static partial class SectionSettingsSmarts
{
    /// <summary>
    /// Settings below the given name.
    /// </summary>
    public static ISettings Section(this ISettings settings, string name) => new SectionSettings(name, settings);
}
