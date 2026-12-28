using System.Globalization;
using AspDeck.Null;
using Microsoft.Extensions.Configuration;

namespace AspDeck.Setting;

/// <summary>
/// Settings that a configuration of .NET holds.
/// </summary>
public sealed class ConfigurationSettings(Func<IConfiguration> configuration, Func<string> source) : ISettings
{
    private readonly Lazy<IConfiguration> configuration = new(configuration);

    /// <summary>
    /// Settings of a configuration that is there already.
    /// </summary>
    public ConfigurationSettings(IConfiguration configuration) : this(() => configuration, () => "the configuration")
    { }

    public string Value(string name) => Value<string>(name);

    public T Value<T>(string name) where T : IParsable<T> =>
        ValueOr<T>(
            name,
            () => throw new InvalidOperationException($"The setting \"{name}\" is missing in {source()}.")
        );

    public T Value<T>(string name, T fallback) where T : IParsable<T> => ValueOr(name, () => fallback);

    public T[] Values<T>(string name) where T : IParsable<T>
    {
        var positions = NamesBelow(name);
        // .NET holds an empty list as an empty text.
        if ((positions.Length == 0 && Value(name).Length > 0) || positions.Any(IsNoNumber))
            throw new InvalidOperationException($"The setting \"{name}\" in {source()} is no list.");
        return
            positions
                .Select(position => Value<T>($"{name}:{position}"))
                .ToArray();
    }

    public IReadOnlyDictionary<string, T> ValueMap<T>(string name) where T : IParsable<T>
    {
        var keys = NamesBelow(name);
        // .NET holds an empty object as a name without a value.
        if (keys.Length == 0 && IsKnown(name) is false)
            throw new InvalidOperationException($"The setting \"{name}\" is missing in {source()}.");
        if ((keys.Length == 0 && HasValue(name)) || AreConsecutiveFromZero(keys))
            throw new InvalidOperationException($"The setting \"{name}\" in {source()} is no object.");
        return
            keys.ToDictionary(
                key => key,
                key => Value<T>($"{name}:{key}"),
                StringComparer.OrdinalIgnoreCase
            );
    }

    private string[] NamesBelow(string name) =>
        configuration.Value
            .GetSection(name)
            .GetChildren()
            .Select(child => child.Key)
            .ToArray();

    private bool IsKnown(string name) =>
        configuration.Value
            .AsEnumerable(makePathsRelative: true)
            .Any(setting => setting.Key.Equals(name, StringComparison.OrdinalIgnoreCase));

    private bool HasValue(string name) =>
        // IConfiguration answers null for a name without a value.
        new NullFallback<string, bool>(
            configuration.Value[name],
            _ => true,
            () => false
        ).Value();

    private static bool AreConsecutiveFromZero(string[] keys) =>
        // .NET holds a list as an object with the names 0, 1, 2.
        keys.Length > 0
        && keys.SequenceEqual(
            Enumerable.Range(0, keys.Length)
                .Select(position => $"{position}")
        );

    private static bool IsNoNumber(string position) => int.TryParse(position, out _) is false;

    private T ValueOr<T>(string name, Func<T> fallback) where T : IParsable<T> =>
        // IConfiguration answers null for a name it does not know.
        new NullFallback<string, T>(
            configuration.Value[name],
            text => Parsed<T>(name, text),
            fallback
        ).Value();

    private T Parsed<T>(string name, string text) where T : IParsable<T> =>
        T.TryParse(text, CultureWithoutGroupSeparator(), out var value)
            ? value
            // The text stays out of the exception, for it may be a secret.
            : throw new InvalidOperationException(
                $"The setting \"{name}\" in {source()} cannot be read as {typeof(T).Name}."
            );

    private static CultureInfo CultureWithoutGroupSeparator() =>
        // The invariant culture alone reads "1,5" as 15.
        new("") { NumberFormat = { NumberGroupSeparator = "" } };
}
