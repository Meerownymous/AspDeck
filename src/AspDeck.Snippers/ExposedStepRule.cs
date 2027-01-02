using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Snippers.Boilerplate;

namespace AspDeck.Snippers;

/// <summary>Rule that the steps of a use case stay out of the ingredients of an app.</summary>
// A chain counts once, at its last call.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ExposedStepRule() : RuleEnvelope(
    "DECK2003_ExposedStep",
    "An app shows use cases, and none of their steps",
    "'{0}' shows how a use case works. Put it into a use case, and hand that over with .Taking(…).",
    DiagnosticSeverity.Error,
    new OperationInspection<IOperation>(
        (context, operation, descriptor) =>
        {
            foreach (var name in Names(operation))
                context.ReportDiagnostic(Diagnostic.Create(descriptor, name.GetLocation(), name));
        },
        OperationKind.Invocation,
        OperationKind.ObjectCreation
    )
)
{
    private static IEnumerable<SyntaxNode> Names(IOperation operation) =>
        new[] { operation }
            .Where(IsStep)
            .Select(step => new TopLevelParents(step))
            .Where(parents => parents.Any() && !parents.Any(IsStep))
            .Select(_ => Name(operation.Syntax));

    private static bool IsStep(IOperation operation) =>
        operation switch
        {
            IInvocationOperation call => IsOfEluvion(call.TargetMethod),
            IObjectCreationOperation { Type: { } made } => IsOfEluvion(made) || made.AllInterfaces.Any(IsStepContract),
            _ => false
        };

    private static bool IsStepContract(INamedTypeSymbol contract) =>
        IsOfEluvion(contract) &&
        contract.Name is "ISeed" or "ICraft" or "IEffect" or "ITrigger" or "IFlow" or "IFact" or "ISection";

    private static bool IsOfEluvion(ISymbol symbol) =>
        $"{symbol.ContainingNamespace}."
            .StartsWith("Eluvion.");

    private static SyntaxNode Name(SyntaxNode code) =>
        code switch
        {
            InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name: var name } } => name,
            ObjectCreationExpressionSyntax { Type: var name } => name,
            _ => code
        };
}
