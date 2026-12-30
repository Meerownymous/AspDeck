using System.Text.Json.Serialization;

namespace AspDeck.Tests.Http;

/// <summary>
/// State of a parcel, with its own name in JSON.
/// </summary>
public enum ParcelState
{
    [JsonStringEnumMemberName("on-the-way")]
    OnTheWay
}
