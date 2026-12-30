using System.Collections;
using Microsoft.CodeAnalysis;

namespace AspDeck.Rules;

/// <summary>
/// Methods by which a class or record reads itself from a request: TryParse and BindAsync.
/// </summary>
public sealed class BindingMethods(ITypeSymbol symbol) : IEnumerable<ISymbol>
{
    public IEnumerator<ISymbol> GetEnumerator() =>
        WithBases(symbol)
            .Concat(symbol.AllInterfaces)
            .SelectMany(source => source.GetMembers())
            .Where(member => member is { IsStatic: true, Name: "TryParse" or "BindAsync" })
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<ITypeSymbol> WithBases(ITypeSymbol symbol) =>
        new[] { symbol.BaseType }
            .OfType<ITypeSymbol>()
            .SelectMany(WithBases)
            .Prepend(symbol);
}
