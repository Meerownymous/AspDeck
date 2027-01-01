using System.Collections.Immutable;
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
public sealed class DroppedTaskRule : DiagnosticAnalyzer
{
    private readonly IInspection inspection =
        new OperationInspection<IObjectCreationOperation>(Report, OperationKind.ObjectCreation);

    private readonly DiagnosticDescriptor descriptor =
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
            helpLinkUri: "https://github.com/Meerownymous/AspDeck/blob/main/docs/adr/0052-work-is-waited-for-or-stops-the-build.md"
        );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        inspection.Begin(context, descriptor);
    }

    private static void Report(OperationAnalysisContext context, IObjectCreationOperation creation, DiagnosticDescriptor descriptor)
    {
        foreach (var step in
            Works(creation)
                .SelectMany(work => work.DescendantsAndSelf())
        )
            foreach (var dropped in
                DroppedTasks(step)
                    .Concat(AsyncVoids(step))
            )
                context.ReportDiagnostic(Diagnostic.Create(descriptor, step.Syntax.GetLocation(), dropped));
    }

    private static IEnumerable<IOperation> Works(IObjectCreationOperation creation) =>
        new[] { creation }
            .Where(made =>
                $"{made.Type?.OriginalDefinition}"
                    is "AspDeck.Ingredient.Cycle"
                    or "AspDeck.Ingredient.Jobs<TJob>"
            ).SelectMany(made => made.Arguments)
            .Where(argument => argument.Parameter?.Name == "work")
            .Select(argument => argument.Value);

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
