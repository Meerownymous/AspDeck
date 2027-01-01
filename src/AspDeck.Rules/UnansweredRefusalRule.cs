using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AspDeck.Rules;

/// <summary>
/// Analyzer that reports an error if a route leaves a refusal without an answer.
/// </summary>
// It only checks a project that creates a WebApp, because another project can't know the answers of the app.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnansweredRefusalRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor =
        new DiagnosticDescriptor(
            id: "DECK1003_UnansweredRefusal",
            title: "A refusal has no answer",
            messageFormat:
            "'{0}' has no answer. Name one at the route, or for the whole app: "
            + "new RefusalAnswers(new AnswerTo<{0}>(new Conflict409())).",
            category: "AspDeck",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "An app with such a route does not start.",
            helpLinkUri: "https://github.com/Meerownymous/AspDeck/blob/main/docs/use-cases.md#the-usual-answer-to-a-refusal",
            customTags: WellKnownDiagnosticTags.CompilationEnd
        );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(compilation =>
        {
            var creations = new ConcurrentQueue<INamedTypeSymbol>();
            var openRefusals = new ConcurrentQueue<(INamedTypeSymbol Refusal, Location Place)>();
            compilation.RegisterOperationAction(
                operation =>
                {
                    foreach (
                        var created in
                        new[] { operation.Operation.Type }
                            .OfType<INamedTypeSymbol>()
                            .Where(created => created.Name is "WebApp" or "AnswerTo")
                    )
                        creations.Enqueue(created);
                },
                OperationKind.ObjectCreation
            );
            compilation.RegisterOperationAction(
                operation =>
                {
                    foreach (var refusal in OpenRefusals(operation.Operation))
                        openRefusals.Enqueue(refusal);
                },
                OperationKind.Invocation
            );
            compilation.RegisterCompilationEndAction(end =>
            {
                foreach (var diagnostic in Diagnostics(creations.ToArray(), openRefusals))
                    end.ReportDiagnostic(diagnostic);
            });
        });
    }

    private IEnumerable<Diagnostic> Diagnostics(
        INamedTypeSymbol[] creations,
        IEnumerable<(INamedTypeSymbol Refusal, Location Place)> openRefusals
    )
    {
        var answeredNames =
            new HashSet<string>(
                creations
                    .Where(created => $"{created.OriginalDefinition}" == "AspDeck.Eluvion.AnswerTo<TRefusal>")
                    .Select(created => $"{created.TypeArguments[0]}")
            );
        return
            from open in openRefusals
            where creations.Any(created => $"{created}" == "AspDeck.WebApp")
            where answeredNames.Contains($"{open.Refusal}") is false
            where answeredNames.Contains(NameWithoutArguments(open.Refusal)) is false
            select Diagnostic.Create(
                descriptor,
                open.Place,
                open.Refusal.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
            );
    }

    private static IEnumerable<(INamedTypeSymbol Refusal, Location Place)> OpenRefusals(IOperation operation) =>
        from call in new[] { operation }
            .OfType<IInvocationOperation>()
        where $"{call.TargetMethod.ContainingType}" == "AspDeck.Eluvion.RespondingSmarts"
        from outcome in call.TargetMethod.TypeParameters
            .Zip(call.TargetMethod.TypeArguments, (parameter, argument) => (parameter, argument))
        from contract in outcome.parameter.ConstraintTypes
        where $"{contract}" == "Eluvion.IRefusal"
        from refusal in new[] { outcome.argument }
            .OfType<INamedTypeSymbol>()
        where IsUsual(refusal) is false
        select (refusal, call.Syntax.GetLocation());

    private static bool IsUsual(INamedTypeSymbol refusal) =>
        new[]
        {
            "Eluvion.Refusal.NoSuch",
            "Eluvion.Refusal.Unacceptable",
            "Eluvion.Refusal.Forbidden",
            "Eluvion.Refusal.Conflict"
        }.Contains(NameWithoutArguments(refusal));

    private static string NameWithoutArguments(INamedTypeSymbol symbol) =>
        symbol.ToDisplayString(
            SymbolDisplayFormat.CSharpErrorMessageFormat
                .WithGenericsOptions(SymbolDisplayGenericsOptions.None)
        );
}
