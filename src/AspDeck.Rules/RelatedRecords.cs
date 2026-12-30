using System.Collections;
using Microsoft.CodeAnalysis;

namespace AspDeck.Rules;

/// <summary>
/// Class or record with its bases, its derived ones and those in its properties, all the way down.
/// </summary>
// As ASP.NET does, it passes over an array and a dictionary.
public sealed class RelatedRecords(ITypeSymbol record, Func<ITypeSymbol, bool> isRelated) : IEnumerable<ITypeSymbol>
{
    private const int MAX_RECORDS = 500;

    public IEnumerator<ITypeSymbol> GetEnumerator()
    {
        var knownRecords = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var openRecords = new Stack<ITypeSymbol>([record]);
        while (openRecords.Count > 0 && knownRecords.Count < MAX_RECORDS)
        {
            var next = openRecords.Pop();
            if (IsOutsideFramework(next) && knownRecords.Add(next))
            {
                foreach (var neighbour in Neighbours(next))
                    openRecords.Push(neighbour);
                yield return next;
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<ITypeSymbol> Neighbours(ITypeSymbol symbol) =>
        new ValidatedProperties(symbol)
            .Select(property => property.Type)
            .Append(symbol.BaseType)
            .Concat(
                DerivedRecords(symbol)
            ).OfType<ITypeSymbol>()
            .SelectMany(ListItems)
            .Where(neighbour =>
                isRelated(neighbour)
                && !new ExemptingAttributes(neighbour.GetAttributes())
                    .Any()
            );

    private static IEnumerable<ITypeSymbol> DerivedRecords(ITypeSymbol symbol) =>
        symbol.GetAttributes()
            .Where(attribute => attribute.AttributeClass is { Name: "JsonDerivedTypeAttribute" })
            .SelectMany(attribute => attribute.ConstructorArguments.Take(1))
            .Select(argument => argument.Value)
            .OfType<ITypeSymbol>();

    private static IEnumerable<ITypeSymbol> ListItems(ITypeSymbol symbol) =>
        new[] { symbol }
            .OfType<INamedTypeSymbol>()
            .Where(list => list.TypeArguments.Length == 1 && IsListOrNullable(list))
            .Select(list => list.TypeArguments[0])
            .Append(symbol)
            .Take(1);

    private static bool IsListOrNullable(INamedTypeSymbol symbol) =>
        symbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
        || symbol.AllInterfaces
            .Any(contract => contract.SpecialType == SpecialType.System_Collections_IEnumerable);

    private static bool IsOutsideFramework(ITypeSymbol symbol) =>
        symbol is { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface }
        && $"{symbol.ContainingNamespace}." is var space
        && !space.StartsWith("System.", StringComparison.Ordinal)
        && !space.StartsWith("Microsoft.", StringComparison.Ordinal);
}
