using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Snippers.Boilerplate;

namespace AspDeck.Snippers;

/// <summary>Rule that a lambda in the ingredients of an app only fills a wish, and never asks the memory.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BusyLambdaRule() : RuleEnvelope(
    "DECK2004_BusyLambda",
    "A lambda of an app only fills a wish",
    "This lambda {0}. Put that into the use case, and only fill its wish here.",
    DiagnosticSeverity.Error,
    new OperationInspection<IOperation>(
        (context, operation, descriptor) =>
        {
            foreach (var (work, text) in Works(operation))
                context.ReportDiagnostic(Diagnostic.Create(descriptor, work.GetLocation(), text));
        },
        OperationKind.AnonymousFunction,
        OperationKind.Invocation
    )
)
{
    private static IEnumerable<(SyntaxNode Work, string Text)> Works(IOperation operation) =>
        operation switch
        {
            IAnonymousFunctionOperation lambda when FillsWish(lambda) =>
                WishWorks(lambda)
                    .Take(1),
            IInvocationOperation call when AsksMemory(call) && IsOutermostInLambda(call) => [(call.Syntax, "asks the memory")],
            _ => []
        };

    private static IEnumerable<(SyntaxNode, string)> WishWorks(IAnonymousFunctionOperation lambda) =>
        lambda.Syntax is AnonymousFunctionExpressionSyntax { Block: { } block }
            ? [(block, "has a block of statements")]
            : lambda.Descendants()
                .Where(Decides)
                .Select(step => (step.Syntax, "makes a decision"));

    private static bool Decides(IOperation step) =>
        step is IConditionalOperation
            or ISwitchExpressionOperation
            or ICoalesceOperation
            or IConditionalAccessOperation
            or IIsPatternOperation
            or IIsTypeOperation
            or IBinaryOperation { Type.SpecialType: SpecialType.System_Boolean };

    private static bool FillsWish(IAnonymousFunctionOperation lambda) =>
        new TopLevelParents(lambda)
            .SkipWhile(parent => parent is not IInvocationOperation and not IObjectCreationOperation)
            .Take(1)
            .OfType<IInvocationOperation>()
            .Any(call =>
                call.TargetMethod.Name == "Taking" &&
                $"{call.TargetMethod.ContainingType}" == "AspDeck.Eluvion.TakingSmarts"
            );

    private static bool IsOutermostInLambda(IInvocationOperation call)
    {
        var parents = new TopLevelParents(call);
        return
            parents
                .OfType<IAnonymousFunctionOperation>()
                .Any() &&
            !parents
                .OfType<IInvocationOperation>()
                .Any(AsksMemory);
    }

    private static bool AsksMemory(IInvocationOperation call) =>
        $"{call.TargetMethod.ContainingNamespace}."
            .StartsWith("Apia.") &&
        call.TargetMethod.ReturnType.Name is "Task" or "ValueTask" or "IAsyncEnumerable";
}
