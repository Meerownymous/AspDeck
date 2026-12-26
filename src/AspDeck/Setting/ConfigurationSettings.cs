using System.Globalization;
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
        var positions =
            configuration.Value
                .GetSection(name)
                .GetChildren()
                .Select(child => child.Key)
                .ToArray();
        // .NET holds an empty list as an empty text.
        if ((positions.Length == 0 && Value(name).Length > 0) || positions.Any(IsNoNumber))
            throw new InvalidOperationException($"The setting \"{name}\" in {source()} is no list.");
        return
            positions
                .Select(position => Value<T>($"{name}:{position}"))
                .ToArray();
    }

    private static bool IsNoNumber(string position) => int.TryParse(position, out _) is false;

    private T ValueOr<T>(string name, Func<T> fallback) where T : IParsable<T>
    {
        var text = configuration.Value[name];
        // IConfiguration answers null for a name it does not know.
#pragma warning disable STRICT1016
        return text == null ? fallback() : Parsed<T>(name, text);
#pragma warning restore STRICT1016
    }

    private T Parsed<T>(string name, string text) where T : IParsable<T> =>
        T.TryParse(text, CultureWithoutGroupSeparator(), out var value)
            ? value
            // The text stays out of the exception, for it may be a secret.
            : throw new InvalidOperationException(
                $"The setting \"{name}\" in {source()} cannot be read as {typeof(T).Name}."
            );

    // The invariant culture alone reads "1,5" as 15.
    private static CultureInfo CultureWithoutGroupSeparator() =>
        new("") { NumberFormat = { NumberGroupSeparator = "" } };
}
