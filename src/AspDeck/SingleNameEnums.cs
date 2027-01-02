using System.Text.Json;
using System.Text.Json.Serialization;
using AspDeck.Null;

namespace AspDeck;

/// <summary>
/// Converter that reads exactly one name of an enum, or a list of names if the enum has Flags.
/// </summary>
// Options with another TypeInfoResolver get the given converter.
public sealed class SingleNameEnums(JsonSerializerOptions options, JsonStringEnumConverter inner) : JsonConverterFactory
{
    private readonly JsonSerializerOptions ownOptions = options;

    public override bool CanConvert(Type typeToConvert) => inner.CanConvert(typeToConvert);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        ReferenceEquals(options.TypeInfoResolver, ownOptions.TypeInfoResolver)
        && typeToConvert.IsDefined(typeof(FlagsAttribute), false) is false
            ? new SingleNameEnum(
                typeToConvert,
                new JsonSerializerOptions { Converters = { inner } },
                new JsonSerializerOptions { Converters = { KeyConverter(options) } }
            )
            : inner.CreateConverter(typeToConvert, options);

    private JsonConverter KeyConverter(JsonSerializerOptions options) =>
        new NullFallback<JsonNamingPolicy, JsonConverter>(
            options.DictionaryKeyPolicy,
            policy => new JsonStringEnumConverter(policy, allowIntegerValues: false),
            () => inner
        ).Value();
}
