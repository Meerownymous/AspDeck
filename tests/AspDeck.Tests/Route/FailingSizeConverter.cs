using System.Text.Json;
using System.Text.Json.Serialization;

namespace AspDeck.Tests.Route;

/// <summary>
/// Converter that throws a FormatException for each size it reads.
/// </summary>
public sealed class FailingSizeConverter : JsonConverter<CupSize>
{
    public override CupSize Read(ref Utf8JsonReader reader, Type converted, JsonSerializerOptions options) =>
        throw new FormatException("secret");

    public override void Write(Utf8JsonWriter writer, CupSize value, JsonSerializerOptions options) =>
        writer.WriteStringValue($"{value}");
}
