namespace AspDeck.Setting;

/// <summary>
/// Settings that refuse an empty text with an exception that names who reads them.
/// </summary>
public sealed class NonEmptySettings(string readerName, ISettings inner) : ISettings
{
    public string Value(string name) => Value<string>(name);

    public T Value<T>(string name) where T : IParsable<T> =>
        FilledOrThrow(
            name,
            inner.Value<T>(name)
        );

    public T Value<T>(string name, T fallback) where T : IParsable<T> =>
        FilledOrThrow(
            name,
            inner.Value(name, fallback)
        );

    public T[] Values<T>(string name) where T : IParsable<T> =>
        inner
            .Values<T>(name)
            .Select(value => FilledOrThrow(name, value))
            .ToArray();

    public IReadOnlyDictionary<string, T> ValueMap<T>(string name) where T : IParsable<T> =>
        inner
            .ValueMap<T>(name)
            .ToDictionary(
                setting => setting.Key,
                setting => FilledOrThrow($"{name}:{setting.Key}", setting.Value),
                StringComparer.OrdinalIgnoreCase
            );

    private T FilledOrThrow<T>(string name, T value) =>
        $"{value}".Length > 0
            ? value
            : throw new InvalidOperationException($"The setting \"{name}\" of the {readerName} is empty.");
}
