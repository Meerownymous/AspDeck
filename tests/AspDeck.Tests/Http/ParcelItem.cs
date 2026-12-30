using System.ComponentModel.DataAnnotations;

namespace AspDeck.Tests.Http;

/// <summary>
/// Some pieces of one thing in a parcel.
/// </summary>
public sealed record ParcelItem([Range(1, 9)] int Count);
