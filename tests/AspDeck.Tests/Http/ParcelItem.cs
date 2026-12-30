using System.ComponentModel.DataAnnotations;

namespace AspDeck.Tests.Http;

/// <summary>
/// Number of pieces of one item in a parcel.
/// </summary>
public sealed record ParcelItem([Range(1, 9)] int Count);
