using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AspDeck.Rules;

/// <summary>
/// Analyzer that warns of a record a Get or a Delete cannot fill.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnfillableRecordAnalyzer : DiagnosticAnalyzer
{
    // RS2002 looks for the descriptor in a field.
    private readonly DiagnosticDescriptor deck1 =
        new DiagnosticDescriptor(
            id: "DECK1",
            title: "Get and Delete read no body",
            messageFormat: "{0} reads no body, so nothing fills '{1}'. Take values of the path, or use Post, Put or Patch.",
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
        from route in Known(creation.Type)
        where route.ToDisplayString() is "AspDeck.Route.Get" or "AspDeck.Route.Delete"
        from argument in creation.ChildOperations
        from function in Functions(argument)
        from parameter in function.Parameters
        where IsUnfillable(parameter)
        select Diagnostic.Create(
            deck1,
            ParameterLocation(parameter, argument.Syntax),
            route.Name.ToUpperInvariant(),
            parameter.Name
        );

    /// <summary>
    /// Function written in place or named, none for one that a variable holds.
    /// </summary>
    private static IEnumerable<IMethodSymbol> Functions(IOperation operation) =>
        operation.Kind switch
        {
            OperationKind.Argument or OperationKind.Conversion or OperationKind.DelegateCreation =>
                operation.ChildOperations.SelectMany(Functions),
            OperationKind.AnonymousFunction =>
                Known(operation)
                    .OfType<IAnonymousFunctionOperation>()
                    .Select(function => function.Symbol),
            OperationKind.MethodReference =>
                Known(operation)
                    .OfType<IMethodReferenceOperation>()
                    .Select(reference => reference.Method),
            _ => []
        };

    private static bool IsUnfillable(IParameterSymbol parameter) =>
        WithoutNullable(parameter.Type).IsRecord
        // The login fills it.
        && WithoutNullable(parameter.Type)
            .ToDisplayString() is not "AspDeck.User"
        // An attribute such as [FromBody] names another source.
        && parameter.GetAttributes().IsEmpty
        && !ReadsItself(
            WithoutNullable(parameter.Type)
        );

    /// <summary>
    /// Struct inside its Nullable, or the symbol itself.
    /// </summary>
    private static ITypeSymbol WithoutNullable(ITypeSymbol symbol) =>
        Known(symbol)
            .OfType<INamedTypeSymbol>()
            .Where(named => named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            .Select(named => named.TypeArguments[0])
            .Append(symbol)
            .First();

    /// <summary>
    /// Whether the record brings the method by which ASP.NET reads it from a text or a request.
    /// </summary>
    private static bool ReadsItself(ITypeSymbol record) =>
        WithBases(record)
            .Concat(record.AllInterfaces)
            .SelectMany(source => source.GetMembers())
            .Any(member => member is { IsStatic: true, Name: "TryParse" or "BindAsync" });

    private static IEnumerable<ITypeSymbol> WithBases(ITypeSymbol symbol) =>
        Known(symbol.BaseType)
            .SelectMany(WithBases)
            .Prepend(symbol);

    /// <summary>
    /// Place of the parameter, or of the argument if the function stands elsewhere.
    /// </summary>
    private static Location ParameterLocation(IParameterSymbol parameter, SyntaxNode argument) =>
        parameter.Locations
            .Where(location => location.SourceTree == argument.SyntaxTree && argument.Span.Contains(location.SourceSpan))
            .Append(argument.GetLocation())
            .First();

    // Roslyn answers null where a symbol has no type or no base, and OfType drops it.
    private static IEnumerable<T> Known<T>(T? symbol) where T : class =>
        new[] { symbol }
            .OfType<T>();
}
