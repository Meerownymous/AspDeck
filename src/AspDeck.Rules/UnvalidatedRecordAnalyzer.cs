using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AspDeck.Rules;

/// <summary>
/// Analyzer that warns of a value whose validation rules ASP.NET does not know.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnvalidatedRecordAnalyzer : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor deck2 =
        new DiagnosticDescriptor(
            id: "DECK2",
            title: "ASP.NET checks the rules of a marked record alone",
            messageFormat:
            "ASP.NET checks no rule in '{0}'. "
            + "Mark it with [ValidatableType], as a public record or class, and call AddValidation.",
            category: "AspDeck",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "Every value passes, also one that breaks a rule.",
            helpLinkUri: "https://github.com/Meerownymous/AspDeck/blob/main/docs/routes.md#rules-for-a-value"
        );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(deck2);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(project =>
        {
            var validatedRecords =
                new Lazy<HashSet<ITypeSymbol>>(() =>
                    new HashSet<ITypeSymbol>(
                        new MarkedRecords(project.Compilation)
                            .SelectMany(record =>
                                new RelatedRecords(
                                    record,
                                    related => related.DeclaredAccessibility == Accessibility.Public
                                )
                            ),
                        SymbolEqualityComparer.Default
                    )
                );
            project.RegisterOperationAction(
                operation =>
                {
                    foreach (var diagnostic in Diagnostics(operation.Operation, validatedRecords))
                        operation.ReportDiagnostic(diagnostic);
                },
                OperationKind.ObjectCreation
            );
        });
    }

    private IEnumerable<Diagnostic> Diagnostics(IOperation creation, Lazy<HashSet<ITypeSymbol>> validatedRecords) =>
        from taken in
            JsonBodies(creation)
                .Concat(
                    FunctionValues(creation)
                )
        from record in new TakenRecords(taken.Symbol)
        where
            HasRules(record)
            && !validatedRecords.Value.Contains(record)
        select Diagnostic.Create(
            deck2,
            taken.Location,
            record.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
        );

    private static bool HasRules(ITypeSymbol record) =>
        !new ExemptingAttributes(record.GetAttributes())
            .Any()
        && new RelatedRecords(record, _ => true)
            .Where(related => related.TypeKind != TypeKind.Interface)
            .SelectMany(related => new ValidationRules(related))
            .Any();

    private static IEnumerable<(ITypeSymbol Symbol, Location Location)> JsonBodies(IOperation creation) =>
        new[] { creation.Type }
            .OfType<INamedTypeSymbol>()
            .Where(body => $"{body.OriginalDefinition}" == "AspDeck.Http.JsonBody<T>")
            .Select(body => (body.TypeArguments[0], creation.Syntax.GetLocation()));

    private static IEnumerable<(ITypeSymbol Symbol, Location Location)> FunctionValues(IOperation creation) =>
        new FunctionParameters(
            Functions(creation)
        ).Where(handed =>
            !new ExemptingAttributes(handed.Parameter.GetAttributes())
                .Any()
            && !IsServiceOrUnfillable(creation, handed.Parameter)
        ).Select(handed => (handed.Parameter.Type, handed.Location));

    private static IEnumerable<IOperation> Functions(IOperation creation) =>
        $"{creation.Type?.OriginalDefinition}" switch
        {
            "AspDeck.Http.ParameterRequestValue<T>" =>
                creation.Descendants()
                    .OfType<IReturnOperation>(),
            "AspDeck.Http.AsHttpAnswer"
                or "AspDeck.Route.HttpMethodRoute"
                or "AspDeck.Route.Get"
                or "AspDeck.Route.Delete"
                or "AspDeck.Route.Post"
                or "AspDeck.Route.Put"
                or "AspDeck.Route.Patch" =>
                creation.ChildOperations,
            _ => []
        };

    private static bool IsServiceOrUnfillable(IOperation creation, IParameterSymbol parameter) =>
        $"{creation.Type}" is "AspDeck.Route.Get" or "AspDeck.Route.Delete"
        && !parameter.GetAttributes()
            .Any(attribute => attribute.AttributeClass is { Name: "FromBodyAttribute" or "FromFormAttribute" or "AsParametersAttribute" })
        && !new TakenRecords(parameter.Type)
            .SelectMany(record => new BindingMethods(record))
            .Any();
}
