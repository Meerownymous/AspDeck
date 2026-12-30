using System.Collections;
using Microsoft.CodeAnalysis;

namespace AspDeck.Rules;

/// <summary>
/// Public classes and records of a project and its references that have a ValidatableType.
/// </summary>
public sealed class MarkedRecords(Compilation project) : IEnumerable<ITypeSymbol>
{
    public IEnumerator<ITypeSymbol> GetEnumerator() =>
        project.SourceModule.ReferencedAssemblySymbols
            .Where(MayHaveMarks)
            .Prepend(project.Assembly)
            .SelectMany(assembly => Declared(assembly.GlobalNamespace))
            .Where(symbol =>
                symbol.DeclaredAccessibility == Accessibility.Public
                && symbol.GetAttributes()
                    .Any(attribute =>
                        attribute.AttributeClass is { Name: "ValidatableTypeAttribute" }
                    )
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static bool MayHaveMarks(IAssemblySymbol assembly) =>
        !assembly.Name.StartsWith("Microsoft.", StringComparison.Ordinal)
        && assembly.Modules
            .SelectMany(module => module.ReferencedAssemblies)
            .Any(reference => reference.Name == "Microsoft.Extensions.Validation");

    private static IEnumerable<INamedTypeSymbol> Declared(INamespaceOrTypeSymbol space) =>
        space.GetMembers()
            .OfType<INamespaceOrTypeSymbol>()
            .SelectMany(Declared)
            .Concat(
                new[] { space }
                    .OfType<INamedTypeSymbol>()
            );
}
