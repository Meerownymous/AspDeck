using System.Text.Json.Serialization;

namespace AspDeck.Tests.Http;

/// <summary>
/// Where a parcel is, with a name of its own in JSON.
/// </summary>
public enum ParcelState
{
    [JsonStringEnumMemberName("on-the-way")]
    OnTheWay
}
