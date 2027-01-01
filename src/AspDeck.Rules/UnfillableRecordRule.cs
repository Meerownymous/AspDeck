using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Snippers.Boilerplate;

namespace AspDeck.Rules;

/// <summary>
/// Analyzer that warns about a record, a JsonBody or a Base64Body that a Get or a Delete can't fill.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnfillableRecordRule : DiagnosticAnalyzer
{
    private readonly IInspection inspection =
        new OperationInspection<IObjectCreationOperation>(Report, OperationKind.ObjectCreation);

    private readonly DiagnosticDescriptor descriptor =
        new DiagnosticDescriptor(
            id: "DECK1001_UnfillableRecord",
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

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        inspection.Begin(context, descriptor);
    }

    private static void Report(OperationAnalysisContext context, IObjectCreationOperation creation, DiagnosticDescriptor descriptor)
    {
        foreach (var diagnostic in
            UnfillableParameters(creation, descriptor)
                .Concat(UnfillableBodies(creation, descriptor))
        )
            context.ReportDiagnostic(diagnostic);
    }

    private static IEnumerable<Diagnostic> UnfillableParameters(IOperation creation, DiagnosticDescriptor descriptor) =>
        from route in BodilessRoutes(creation)
        from handed in new FunctionParameters(creation.ChildOperations)
        where IsUnfillable(handed.Parameter)
        select Diagnostic.Create(
            descriptor,
            handed.Location,
            route.Name.ToUpperInvariant(),
            handed.Parameter.Name
        );

    private static IEnumerable<Diagnostic> UnfillableBodies(IOperation creation, DiagnosticDescriptor descriptor) =>
        from body in new[] { creation.Type }
            .OfType<ITypeSymbol>()
        where body.OriginalDefinition.ToDisplayString() is "AspDeck.Http.JsonBody<T>" or "AspDeck.Http.Base64Body"
        from route in SurroundingRoutes(creation)
            .SelectMany(BodilessRoutes)
            .Take(1)
        select Diagnostic.Create(
            descriptor,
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

    private static bool IsUnfillable(IParameterSymbol parameter) =>
        WithoutNullable(parameter.Type).IsRecord
        && WithoutNullable(parameter.Type)
            .ToDisplayString() is not "AspDeck.User"
        && parameter.GetAttributes().IsEmpty
        && !new BindingMethods(WithoutNullable(parameter.Type))
            .Any();

    private static ITypeSymbol WithoutNullable(ITypeSymbol symbol) =>
        symbol.GetMembers("Value")
            .OfType<IPropertySymbol>()
            .Where(_ => symbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            .Select(held => held.Type)
            .Append(symbol)
            .First();
}
