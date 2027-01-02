using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using AspDeck.Null;

namespace AspDeck;

/// <summary>
/// Converter that refuses a list of names for an enum, and does everything else like the given options.
/// </summary>
// A name given by JsonStringEnumMemberName may have a comma.
public sealed class SingleNameEnum(
    Type names, JsonSerializerOptions inner, JsonSerializerOptions keys
) : JsonConverter<object>
{
    private readonly string[] namesWithComma =
        names
            .GetFields()
            .SelectMany(field => field.GetCustomAttributes<JsonStringEnumMemberNameAttribute>())
            .Select(renamed => renamed.Name)
            .Where(name => name.Contains(','))
            .ToArray();

    public override bool CanConvert(Type typeToConvert) => typeToConvert == names;

    public override object Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String
            ? Value($"{reader.GetString()}")
            : throw new JsonException($"{names.Name} takes a name.");

    public override object ReadAsPropertyName(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options
    ) =>
        Value($"{reader.GetString()}");

    public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, names, inner);

    public override void WriteAsPropertyName(Utf8JsonWriter writer, object value, JsonSerializerOptions options) =>
        writer.WritePropertyName($"{JsonSerializer.SerializeToElement(value, names, keys)}");

    private object Value(string text) =>
        text.Contains(',') is false || namesWithComma.Contains(text.Trim())
            ? new NullFallback<object>(
                JsonSerializer.Deserialize(
                    JsonSerializer.Serialize(text),
                    names,
                    inner
                ),
                () => throw new JsonException($"{names.Name} takes a name.")
            ).Value()
            : throw new JsonException($"{names.Name} takes only one name.");
}
