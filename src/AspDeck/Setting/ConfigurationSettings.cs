using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace AspDeck.Setting;

/// <summary>
/// Settings that a configuration of .NET holds.
/// </summary>
// An exception names the source, and keeps the value to itself, for it may be a secret.
public sealed class ConfigurationSettings(Func<IConfiguration> configuration, Func<string> source) : ISettings
{
    /// <summary>
    /// Settings of a configuration that is there already.
    /// </summary>
    public ConfigurationSettings(IConfiguration configuration) : this(() => configuration, () => "the configuration")
    { }

    public string Value(string name) => Value<string>(name);

    public T Value<T>(string name) where T : IParsable<T> =>
        Found(
            configuration()[name],
            text => Parsed<T>(name, text),
            () => throw new InvalidOperationException($"The setting \"{name}\" is missing in {source()}.")
        );

    public T Value<T>(string name, T fallback) where T : IParsable<T> =>
        Found(
            configuration()[name],
            text => Parsed<T>(name, text),
            () => fallback
        );

    private static T Found<T>(string? text, Func<string, T> textAsValue, Func<T> missing) =>
        // IConfiguration answers null for a name it does not know.
#pragma warning disable STRICT1016
        text == null ? missing() : textAsValue(text);
#pragma warning restore STRICT1016

    private T Parsed<T>(string name, string text) where T : IParsable<T> =>
        T.TryParse(text, UngroupedCulture(), out var value)
            ? value
            : throw new InvalidOperationException(
                $"The setting \"{name}\" in {source()} cannot be read as {typeof(T).Name}."
            );

    // The invariant culture alone reads "1,5" as 15.
    private static CultureInfo UngroupedCulture() => new("") { NumberFormat = { NumberGroupSeparator = "" } };
}
