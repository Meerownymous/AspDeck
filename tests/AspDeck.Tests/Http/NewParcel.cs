using System.ComponentModel.DataAnnotations;

namespace AspDeck.Tests.Http;

/// <summary>
/// Wish for a parcel to one address.
/// </summary>
public sealed record NewParcel(
    [Range(1, 30)] int Kilograms,
    ParcelAddress Address,
    IReadOnlyList<ParcelItem> Items
) : IValidatableObject
{
    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext context) =>
        Items.Count > Kilograms
            ? [new ValidationResult("An item weighs a kilogram at least.", [nameof(Items)])]
            : [];
}
