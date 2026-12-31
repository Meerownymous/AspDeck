namespace AspDeck.Setting;

/// <summary>
/// Settings that refuse a number outside of a range with an exception that names the setting.
/// </summary>
// It only reads numbers. Both ends belong to the range. A fallback isn't checked.
public sealed class RangedSettings(double min, double max, ISettings inner) : ISettings
{
    public string Value(string name) => Value<string>(name);

    public T Value<T>(string name) where T : IParsable<T> =>
        InRangeOrThrow(
            name,
            inner.Value<T>(name),
            inner.Value<double>(name)
        );

    public T Value<T>(string name, T fallback) where T : IParsable<T> =>
        InRangeOrThrow(
            name,
            inner.Value(name, fallback),
            inner.Value(name, min)
        );

    public T[] Values<T>(string name) where T : IParsable<T> =>
        inner
            .Values<T>(name)
            .Zip(
                inner.Values<double>(name),
                (value, number) => InRangeOrThrow(name, value, number)
            ).ToArray();

    public IReadOnlyDictionary<string, T> ValueMap<T>(string name) where T : IParsable<T>
    {
        var numbers = inner.ValueMap<double>(name);
        return
            inner
                .ValueMap<T>(name)
                .ToDictionary(
                    setting => setting.Key,
                    setting => InRangeOrThrow($"{name}:{setting.Key}", setting.Value, numbers[setting.Key]),
                    StringComparer.OrdinalIgnoreCase
                );
    }

    private T InRangeOrThrow<T>(string name, T value, double number) =>
        number >= min && number <= max
            ? value
            : throw new InvalidOperationException(
                min <= max
                    ? FormattableString.Invariant($"The setting \"{name}\" is outside of {min} to {max}.")
                    : FormattableString.Invariant(
                        $"The range {min} to {max} of the setting \"{name}\" has no number. Put the smaller one first."
                    )
            );
}
