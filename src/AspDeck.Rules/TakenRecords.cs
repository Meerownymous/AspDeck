using System.Collections;
using Microsoft.CodeAnalysis;

namespace AspDeck.Rules;

/// <summary>
/// Class or record of a value, or of its items if it is a list.
/// </summary>
public sealed class TakenRecords(ITypeSymbol value) : IEnumerable<ITypeSymbol>
{
    public IEnumerator<ITypeSymbol> GetEnumerator() =>
        new[] { WithoutNullable(value) }
            .SelectMany(ItemsOrItself)
            .Select(WithoutNullable)
            .Where(record => record is { TypeKind: TypeKind.Class or TypeKind.Struct })
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<ITypeSymbol> ItemsOrItself(ITypeSymbol symbol) =>
        symbol.AllInterfaces
            .Concat(
                new[] { symbol }
                    .OfType<INamedTypeSymbol>()
            ).Where(list => list.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
            .Select(list => list.TypeArguments[0])
            .Append(symbol)
            .Take(1);

    private static ITypeSymbol WithoutNullable(ITypeSymbol symbol) =>
        new[] { symbol }
            .OfType<INamedTypeSymbol>()
            .Where(nullable => nullable.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            .Select(nullable => nullable.TypeArguments[0])
            .Append(symbol)
            .First();
}
