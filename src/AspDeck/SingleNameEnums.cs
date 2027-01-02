using System.Text.Json;
using System.Text.Json.Serialization;
using AspDeck.Null;

namespace AspDeck;

/// <summary>
/// Converter that reads exactly one name of an enum, or a list of names if the enum has Flags.
/// </summary>
// It does this for the given options and every copy that has the same TypeInfoResolver. OpenAPI describes the JSON with a
// copy that has its own one, and gets the given converter, because .NET only lists the names of an enum for that one.
// Equal options share their converters, so a test for the same options would depend on which were used first.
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
