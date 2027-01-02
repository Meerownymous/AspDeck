using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AspDeck.Rules;

/// <summary>
/// Analyzer that reports an error if a route leaves an outcome of its function or use case without an answer.
/// </summary>
// It only looks for the answer to a refusal in an app that is a single project. In any other app, only the start finds that it is
// missing.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnansweredRefusalRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor =
        new DiagnosticDescriptor(
            id: "DECK1003_UnansweredRefusal",
            title: "An outcome has no answer",
            messageFormat: "'{0}' has no answer. {1}.",
            category: "AspDeck",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "An app with such a route does not start.",
            helpLinkUri: "https://github.com/Meerownymous/AspDeck/blob/main/docs/use-cases.md#the-usual-answer-to-an-outcome",
            customTags: WellKnownDiagnosticTags.CompilationEnd
        );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var answers = Known(start.Compilation, "AspDeck.Http.UsualCaseAnswer");
            if (answers.Count > 0)
                CheckGoodCases(start);
            if (answers.Count > 0 && start.Compilation.SourceModule.ReferencedAssemblySymbols.Any(KnowsAspDeck) is false)
                Check(start);
        });
    }

    private void CheckGoodCases(CompilationStartAnalysisContext start)
    {
        var httpAnswer = Known(start.Compilation, "AspDeck.IHttpAnswer");
        var refusal = Known(start.Compilation, "Replycate.IRefusal");
        var secondGoodCases = new ConcurrentQueue<Diagnostic>();
        start.RegisterOperationAction(
            found =>
            {
                var goodCases =
                    Cases(found.Operation, httpAnswer, refusal)
                        .Where(declared => IsOpen(declared) is false)
                        .Where(declared => IsRefusal(declared, refusal) is false)
                        .Where(declared => IsOfReplycate(declared) is false)
                        .ToArray();
                if (goodCases.Length > 1)
                    secondGoodCases.Enqueue(
                        Diagnostic.Create(
                            descriptor,
                            found.Operation.Syntax.GetLocation(),
                            Code(goodCases[1]),
                            $"The good outcome is '{Code(goodCases[0])}' already. Name an answer for each outcome with .Responding(…)"
                        )
                    );
            },
            OperationKind.Conversion
        );
        start.RegisterCompilationEndAction(end =>
        {
            foreach (var secondGoodCase in secondGoodCases)
                end.ReportDiagnostic(secondGoodCase);
        });
    }

    private void Check(CompilationStartAnalysisContext start)
    {
        var smarts = Known(start.Compilation, "AspDeck.Eluvion.RespondingSmarts");
        var answerTo = Known(start.Compilation, "AspDeck.Feature.AnswerTo`1");
        var app = Known(start.Compilation, "AspDeck.WebApp");
        var refusal = Known(start.Compilation, "Replycate.IRefusal");
        var caseAnswer = Known(start.Compilation, "AspDeck.ICaseAnswer");
        var httpAnswer = Known(start.Compilation, "AspDeck.IHttpAnswer");
        var sources =
            Known(start.Compilation, "AspDeck.IIngredient", "AspDeck.IFeature`1", "AspDeck.IRoute", "AspDeck.ILogin");
        var apps = new ConcurrentQueue<ITypeSymbol>();
        var hiddenAnswers = new ConcurrentQueue<ISymbol>();
        var openRefusals = new ConcurrentQueue<(ITypeSymbol Refusal, Location Place)>();
        var answered =
            new ConcurrentQueue<ITypeSymbol>(
                Known(
                    start.Compilation, "Replycate.NoSuch", "Replycate.Unacceptable",
                    "Replycate.Forbidden", "Replycate.Conflict", "Replycate.Incomplete",
                    "Replycate.Expired", "Replycate.TooMany", "Replycate.Unavailable"
                )
            );
        start.RegisterOperationAction(
            found =>
            {
                switch (found.Operation)
                {
                    case IConversionOperation:
                        foreach (var declared in Cases(found.Operation, httpAnswer, refusal))
                            if (IsRefusal(declared, refusal))
                                openRefusals.Enqueue((declared, found.Operation.Syntax.GetLocation()));
                        break;
                    case IObjectCreationOperation { Type: INamedTypeSymbol created } when app.Contains(created):
                        apps.Enqueue(created);
                        break;
                    case IObjectCreationOperation { Type: INamedTypeSymbol created }
                        when answerTo.Contains(created.OriginalDefinition):
                        answered.Enqueue(created.TypeArguments[0]);
                        break;
                    case ITypeOfOperation { TypeOperand: var named }
                        when caseAnswer.Contains(named) || answerTo.Contains(named.OriginalDefinition):
                        hiddenAnswers.Enqueue(named);
                        break;
                    case IInvocationOperation { TargetMethod: var method } when method.TypeArguments.Any(caseAnswer.Contains):
                        hiddenAnswers.Enqueue(method);
                        break;
                    case IInvocationOperation { TargetMethod: var method } when smarts.Contains(method.ContainingType):
                        foreach (var open in method.TypeParameters.Where(open => open.ConstraintTypes.Any(refusal.Contains)))
                            openRefusals.Enqueue((method.TypeArguments[open.Ordinal], found.Operation.Syntax.GetLocation()));
                        break;
                }
            },
            OperationKind.ObjectCreation,
            OperationKind.Invocation,
            OperationKind.TypeOf,
            OperationKind.Conversion
        );
        start.RegisterSymbolAction(
            declaration =>
            {
                if (
                    declaration.Symbol is IMethodSymbol { DeclaredAccessibility: not Accessibility.Private } method
                    && method.Parameters
                        .SelectMany(parameter => Parts(parameter.Type))
                        .SelectMany(part => part.AllInterfaces.Append(part))
                        .Any(contract => sources.Contains(contract.OriginalDefinition))
                )
                    hiddenAnswers.Enqueue(method);
            },
            SymbolKind.Method
        );
        start.RegisterCompilationEndAction(end =>
        {
            if (apps.Any() && hiddenAnswers.IsEmpty && answered.Any(IsOpen) is false)
                foreach (var (open, place) in
                    openRefusals
                        .Where(open => IsOpen(open.Refusal) is false)
                        .Where(open => answered.Any(known => Answers(known, open.Refusal, end.Compilation)) is false)
                )
                    end.ReportDiagnostic(
                        Diagnostic.Create(
                            descriptor,
                            place,
                            Code(open),
                            $"Name one at the route, or for the whole app: new RefusalAnswers(new AnswerTo<{Code(open)}>(new Conflict409()))"
                        )
                    );
        });
    }

    private static ImmutableArray<ITypeSymbol> Cases(
        IOperation operation,
        ImmutableHashSet<ITypeSymbol> httpAnswer,
        ImmutableHashSet<ITypeSymbol> refusal
    ) =>
        operation is not IConversionOperation { Type: { } target } conversion
            ? ImmutableArray<ITypeSymbol>.Empty
            : conversion.Operand.Type is INamedTypeSymbol { Name: "TakingHttpAnswer", Arity: 2 } answer && httpAnswer.Contains(target)
                ? CasesOf(answer.TypeArguments[1])
                : IsRouteFunction(conversion, target)
                    ? UsualCases(conversion, refusal)
                    : ImmutableArray<ITypeSymbol>.Empty;

    private static ImmutableArray<ITypeSymbol> UsualCases(
        IConversionOperation function,
        ImmutableHashSet<ITypeSymbol> refusal
    )
    {
        var cases =
            new[] { function.OperatorMethod?.ReturnType, function.Operand.Type }
                .OfType<INamedTypeSymbol>()
                .Select(declared => declared.DelegateInvokeMethod)
                .OfType<IMethodSymbol>()
                .Take(1)
                .Select(call => Awaited(call.ReturnType))
                .SelectMany(outcome => CasesOf(outcome))
                .ToImmutableArray();
        return
            cases.Any(declared => IsRefusal(declared, refusal) || IsOfReplycate(declared))
                ? cases
                : ImmutableArray<ITypeSymbol>.Empty;
    }

    private static bool IsRouteFunction(IConversionOperation function, ITypeSymbol target) =>
        target.SpecialType == SpecialType.System_Delegate
        && function.Parent is IArgumentOperation { Parent: IObjectCreationOperation { Type.ContainingNamespace: { } home } }
        && home.ToDisplayString() is "AspDeck.Route" or "AspDeck.Http";

    private static ITypeSymbol Awaited(ITypeSymbol result) =>
        result is INamedTypeSymbol { Name: "Task" or "ValueTask", Arity: 1 } task
            ? task.TypeArguments[0]
            : result;

    private static ImmutableArray<ITypeSymbol> CasesOf(ITypeSymbol outcome) =>
        outcome is INamedTypeSymbol { Name: "OneOf", ContainingNamespace.Name: "OneOf" } union
            ? union.TypeArguments
            : ImmutableArray.Create(outcome);

    private static bool IsRefusal(ITypeSymbol declared, ImmutableHashSet<ITypeSymbol> refusal) =>
        declared.AllInterfaces
            .Append(declared)
            .Any(refusal.Contains);

    private static bool IsOfReplycate(ITypeSymbol declared) =>
        declared.ContainingAssembly is { Name: "Replycate" };

    private static string Code(ITypeSymbol declared) => declared.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

    private static bool Answers(ITypeSymbol known, ITypeSymbol refusal, Compilation compilation) =>
        compilation.ClassifyCommonConversion(known, refusal).IsIdentity
        || (
            known is INamedTypeSymbol { Arity: 0 }
            && known.Name == refusal.Name
            && SymbolEqualityComparer.Default.Equals(known.ContainingSymbol, refusal.ContainingSymbol)
        );

    private static ImmutableHashSet<ITypeSymbol> Known(Compilation compilation, params string[] names) =>
        names
            .Select(compilation.GetTypeByMetadataName)
            .OfType<ITypeSymbol>()
            .ToImmutableHashSet<ITypeSymbol>(SymbolEqualityComparer.Default);

    private static IEnumerable<ITypeSymbol> Parts(ITypeSymbol symbol) =>
        symbol switch
        {
            IArrayTypeSymbol array => Parts(array.ElementType),
            ITypeParameterSymbol open => open.ConstraintTypes.Append(open),
            INamedTypeSymbol named =>
                named.TypeArguments
                    .SelectMany(Parts)
                    .Append(named),
            _ => []
        };

    private static bool IsOpen(ITypeSymbol symbol) =>
        Parts(symbol)
            .OfType<ITypeParameterSymbol>()
            .Any();

    private static bool KnowsAspDeck(IAssemblySymbol assembly) =>
        IsOfAspDeck(assembly.Name) is false
        && assembly.Modules.Any(module => module.ReferencedAssemblies.Any(reference => IsOfAspDeck(reference.Name)));

    private static bool IsOfAspDeck(string assembly) =>
        assembly is "AspDeck" or "AspDeck.Azure" or "AspDeck.Eluvion" or "AspDeck.OpenApi" or "AspDeck.OpenId" or "AspDeck.Testing";
}
