using System.Collections;
using Microsoft.CodeAnalysis;

namespace AspDeck.Rules;

/// <summary>
/// Validation rules that a class or record declares itself, such as a Range or an IValidatableObject.
/// </summary>
// ASP.NET passes over the properties of a record with a TryParse, so those count for none.
public sealed class ValidationRules(ITypeSymbol symbol) : IEnumerable<INamedTypeSymbol>
{
    public IEnumerator<INamedTypeSymbol> GetEnumerator() =>
        symbol.GetAttributes()
            .Concat(
                new ValidatedProperties(symbol)
                    .SelectMany(property => new PropertyAttributes(property))
            ).Select(attribute => attribute.AttributeClass)
            .OfType<INamedTypeSymbol>()
            .Where(IsValidation)
            .Concat(
                symbol.AllInterfaces
                    .Where(contract =>
                        contract.ToDisplayString() == "System.ComponentModel.DataAnnotations.IValidatableObject"
                    )
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static bool IsValidation(INamedTypeSymbol attribute) =>
        attribute.ToDisplayString() == "System.ComponentModel.DataAnnotations.ValidationAttribute"
        || new[] { attribute.BaseType }
            .OfType<INamedTypeSymbol>()
            .Any(IsValidation);
}
