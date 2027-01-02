using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Snippers.Boilerplate;

namespace AspDeck.Rules;

/// <summary>
/// Analyzer that reports an error if the work of a Cycle or of Jobs drops a Task.
/// </summary>
// A Task that the code assigns to a variable or to _ is allowed.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DroppedTaskRule() : RuleEnvelope(
    new DiagnosticDescriptor(
        id: "DECK1002_DroppedTask",
        title: "Work ends ahead of its Task",
        messageFormat:
        "Nobody waits for this '{0}', so the work counts as done too early. "
        + "Await it in an async function.",
        category: "AspDeck",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The app would never see a failure of the Task.",
        helpLinkUri: "https://github.com/Meerownymous/AspDeck/blob/main/docs/adr/0011-an-app-brings-its-analyzer.md"
    ),
    new OperationInspection<IInvocationOperation>(
        (context, call, descriptor) =>
        {
            foreach (var diagnostic in Diagnostics(call, descriptor))
                context.ReportDiagnostic(diagnostic);
        },
        OperationKind.Invocation
    ).Begin
)
{
    private static IEnumerable<Diagnostic> Diagnostics(IInvocationOperation call, DiagnosticDescriptor descriptor) =>
        from work in Works(call)
        from dropped in work
            .DescendantsAndSelf()
            .SelectMany(step =>
                DroppedTasks(step)
                    .Concat(AsyncVoids(step))
                    .Select(name => (step.Syntax, name))
            ).Concat(
                DroppedOutcomes(call)
                    .Where(_ => ReturnsAwaited(work) is false)
                    .Select(name => (work.Syntax, name))
            )
        select Diagnostic.Create(descriptor, dropped.Syntax.GetLocation(), dropped.name);

    private static IEnumerable<IOperation> Works(IInvocationOperation call) =>
        new[] { call }
            .Where(made =>
                made.TargetMethod.Name == "Doing"
                && $"{made.TargetMethod.ContainingType}" == "AspDeck.Ingredient.DoingSmarts"
            ).SelectMany(made => made.Arguments)
            .Where(argument => argument.Parameter?.Name == "work")
            .Select(argument => argument.Value);

    private static IEnumerable<string> DroppedOutcomes(IInvocationOperation call) =>
        call.TargetMethod.TypeParameters
            .Zip(call.TargetMethod.TypeArguments, (parameter, argument) => (parameter.Name, Outcome: WithoutNullable(argument)))
            .Where(given => given.Name == "TOutcome" && IsAwaitable(given.Outcome))
            .Select(given => given.Outcome.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));

    private static bool ReturnsAwaited(IOperation work) =>
        work
            .Descendants()
            .OfType<IReturnOperation>()
            .Any(end => end.ReturnedValue is IAwaitOperation);

    private static ITypeSymbol WithoutNullable(ITypeSymbol symbol) =>
        symbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : symbol;

    private static IEnumerable<string> DroppedTasks(IOperation step) =>
        new[] { step }
            .OfType<IExpressionStatementOperation>()
            .Select(statement => WithoutNullCheck(statement.Operation))
            .Where(operation => operation is not IAssignmentOperation and not IAwaitOperation)
            .Select(operation => operation.Type)
            .OfType<ITypeSymbol>()
            .Where(IsAwaitable)
            .Select(dropped => dropped.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));

    private static IEnumerable<string> AsyncVoids(IOperation step) =>
        new[] { step }
            .OfType<IAnonymousFunctionOperation>()
            .Select(lambda => lambda.Symbol)
            .Concat(
                new[] { step }
                    .OfType<ILocalFunctionOperation>()
                    .Select(function => function.Symbol)
            ).Concat(
                new[] { step }
                    .OfType<IMethodReferenceOperation>()
                    .Select(reference => reference.Method)
            ).Where(function => function is { IsAsync: true, ReturnsVoid: true })
            .Select(_ => "async void");

    private static IOperation WithoutNullCheck(IOperation operation) =>
        operation is IConditionalAccessOperation access
            ? WithoutNullCheck(access.WhenNotNull)
            : operation;

    private static bool IsAwaitable(ITypeSymbol symbol) =>
        symbol
            .GetMembers("GetAwaiter")
            .OfType<IMethodSymbol>()
            .Any(method => method.Parameters.IsEmpty)
        || new[] { symbol.BaseType }
            .OfType<ITypeSymbol>()
            .Any(IsAwaitable);
}
