using System.Collections;
using Microsoft.CodeAnalysis;

namespace AspDeck.Rules;

/// <summary>
/// Properties of a class or record that ASP.NET validates.
/// </summary>
public sealed class ValidatedProperties(ITypeSymbol symbol) : IEnumerable<IPropertySymbol>
{
    private const int IGNORED_ALWAYS = 1;
    private const int IGNORED_WHEN_READING = 5;

    public IEnumerator<IPropertySymbol> GetEnumerator() =>
        new[] { symbol }
            .Where(owner =>
                new BindingMethods(owner)
                    .All(method => !IsParsing(method))
            ).SelectMany(owner => owner.GetMembers())
            .OfType<IPropertySymbol>()
            .Where(property =>
                property is
                {
                    IsStatic: false,
                    IsIndexer: false,
                    DeclaredAccessibility: Accessibility.Public,
                    GetMethod.DeclaredAccessibility: Accessibility.Public
                }
                && !new PropertyAttributes(property)
                    .Any(IsExempting)
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static bool IsParsing(ISymbol method) =>
        method is IMethodSymbol { Name: "TryParse" } parsing
        && parsing.Parameters
            .Take(1)
            .Any(text => text.Type.SpecialType == SpecialType.System_String)
        && parsing.Parameters
            .Any(result => result.RefKind == RefKind.Out);

    private static bool IsExempting(AttributeData attribute) =>
        new ExemptingAttributes([attribute])
            .Any()
        || $"{attribute.AttributeClass}" == "System.Text.Json.Serialization.JsonIgnoreAttribute"
        && attribute.NamedArguments
            .Where(argument => argument.Key == "Condition")
            .All(condition => condition.Value.Value is IGNORED_ALWAYS or IGNORED_WHEN_READING);
}
