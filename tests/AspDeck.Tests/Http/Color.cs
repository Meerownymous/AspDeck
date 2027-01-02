using System.Text.Json.Serialization;

namespace AspDeck.Tests.Http;

/// <summary>
/// Color whose numbers add up to other colors.
/// </summary>
public enum Color
{
    Red,
    Orange,
    Yellow,
    Green,
    [JsonStringEnumMemberName("sky-blue")]
    Blue,
    [JsonStringEnumMemberName("black, white")]
    Striped
}
