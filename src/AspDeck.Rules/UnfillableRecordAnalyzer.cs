using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AspDeck.Rules;

/// <summary>
/// Analyzer that warns of a record or a JsonBody that a Get or a Delete cannot fill.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnfillableRecordAnalyzer : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor deck1 =
        new DiagnosticDescriptor(
            id: "DECK1",
            title: "Get and Delete read no body",
            messageFormat:
            "{0} reads no body, so nothing fills '{1}'. "
            + "Take values of the path or the query, or use Post, Put or Patch.",
            category: "AspDeck",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An app with such a route does not start.",
            helpLinkUri: "https://github.com/Meerownymous/AspDeck/blob/main/docs/adr/0011-an-app-brings-its-analyzer.md"
        );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(deck1);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(
            operation =>
            {
                foreach (var diagnostic in Diagnostics(operation.Operation))
                    operation.ReportDiagnostic(diagnostic);
            },
            OperationKind.ObjectCreation
        );
    }

    private IEnumerable<Diagnostic> Diagnostics(IOperation creation) =>
        UnfillableParameters(creation)
            .Concat(UnfillableJsonBodies(creation));

    private IEnumerable<Diagnostic> UnfillableParameters(IOperation creation) =>
        from route in BodilessRoutes(creation)
        from argument in creation.ChildOperations
        from function in LambdasAndMethodGroups(argument.ChildOperations)
        from parameter in function.Parameters
        where IsUnfillable(parameter)
        select Diagnostic.Create(
            deck1,
            ParameterOrArgumentLocation(parameter, argument.Syntax),
            route.Name.ToUpperInvariant(),
            parameter.Name
        );

    private IEnumerable<Diagnostic> UnfillableJsonBodies(IOperation creation) =>
        from body in new[] { creation.Type }
            .OfType<ITypeSymbol>()
        where body.OriginalDefinition.ToDisplayString() == "AspDeck.Http.JsonBody<T>"
        from route in SurroundingRoutes(creation)
            .SelectMany(BodilessRoutes)
            .Take(1)
        select Diagnostic.Create(
            deck1,
            creation.Syntax.GetLocation(),
            route.Name.ToUpperInvariant(),
            body.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
        );

    private static IEnumerable<ITypeSymbol> BodilessRoutes(IOperation operation) =>
        new[] { operation.Type }
            .OfType<ITypeSymbol>()
            .Where(route => route.ToDisplayString() is "AspDeck.Route.Get" or "AspDeck.Route.Delete");

    private static IEnumerable<IOperation> SurroundingRoutes(IOperation creation) =>
        Ancestors(creation)
            .Where(ancestor => ancestor.Kind == OperationKind.ObjectCreation)
            .Concat(
                Ancestors(creation)
                    .OfType<IInvocationOperation>()
                    .Where(call => call.TargetMethod.Name == "Taking")
                    .SelectMany(call => call.Arguments.Take(1))
                    .Select(receiver => receiver.Value)
            );

    private static IEnumerable<IOperation> Ancestors(IOperation operation) =>
        new[] { operation.Parent }
            .OfType<IOperation>()
            .SelectMany(parent =>
                Ancestors(parent)
                    .Prepend(parent)
            );

    private static IEnumerable<IMethodSymbol> LambdasAndMethodGroups(IEnumerable<IOperation> operations) =>
        operations
            .OfType<IAnonymousFunctionOperation>()
            .Select(function => function.Symbol)
            .Concat(
                operations
                    .OfType<IMethodReferenceOperation>()
                    .Select(reference => reference.Method)
            ).Concat(
                operations
                    .Where(operation => operation.Kind is OperationKind.Conversion or OperationKind.DelegateCreation)
                    .SelectMany(operation => LambdasAndMethodGroups(operation.ChildOperations))
            );

    private static bool IsUnfillable(IParameterSymbol parameter) =>
        WithoutNullable(parameter.Type).IsRecord
        && WithoutNullable(parameter.Type)
            .ToDisplayString() is not "AspDeck.User"
        && parameter.GetAttributes().IsEmpty
        && !HasOwnBinding(
            WithoutNullable(parameter.Type)
        );

    private static ITypeSymbol WithoutNullable(ITypeSymbol symbol) =>
        symbol.GetMembers("Value")
            .OfType<IPropertySymbol>()
            .Where(_ => symbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            .Select(held => held.Type)
            .Append(symbol)
            .First();

    private static bool HasOwnBinding(ITypeSymbol record) =>
        WithBases(record)
            .Concat(record.AllInterfaces)
            .SelectMany(source => source.GetMembers())
            .Any(member => member is { IsStatic: true, Name: "TryParse" or "BindAsync" });

    private static IEnumerable<ITypeSymbol> WithBases(ITypeSymbol symbol) =>
        new[] { symbol.BaseType }
            .OfType<ITypeSymbol>()
            .SelectMany(WithBases)
            .Prepend(symbol);

    private static Location ParameterOrArgumentLocation(IParameterSymbol parameter, SyntaxNode argument) =>
        parameter.Locations
            .Where(location => location.SourceTree == argument.SyntaxTree && argument.Span.Contains(location.SourceSpan))
            .Append(argument.GetLocation())
            .First();
}
