using System.ComponentModel.DataAnnotations;

namespace AspDeck.Tests.Http;

/// <summary>
/// Wish for a parcel, unknown to AddValidation.
/// </summary>
public sealed record UnmarkedParcel([Range(1, 30)] int Kilograms);
