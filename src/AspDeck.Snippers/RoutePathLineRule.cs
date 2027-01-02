using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Snippers.Boilerplate;

namespace AspDeck.Snippers;

/// <summary>Rule that the path of a route stands on the line where the route begins.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RoutePathLineRule() : RuleEnvelope(
    "DECK2001_RoutePathLine",
    "A path stands on the line of its route",
    "The path {0} stands below its route. Write it on the line where the route begins, and the answer below.",
    DiagnosticSeverity.Error,
    new OperationInspection<IObjectCreationOperation>(
        (context, route, descriptor) =>
        {
            foreach (var path in LowerPaths(route))
                context.ReportDiagnostic(Diagnostic.Create(descriptor, path.GetLocation(), path.Expression));
        },
        OperationKind.ObjectCreation
    )
)
{
    private static IEnumerable<ArgumentSyntax> LowerPaths(IObjectCreationOperation route) =>
        route.Arguments
            .Where(IsPath)
            .Select(argument => argument.Syntax)
            .OfType<ArgumentSyntax>()
            .Where(path =>
                IsFirst(path) &&
                Line(path) > Line(route.Syntax)
            );

    private static bool IsPath(IArgumentOperation argument) =>
        argument.Parameter is { Ordinal: 0, Name: "path" or "pattern" } parameter &&
        $"{parameter.ContainingNamespace}" == "AspDeck.Route";

    private static bool IsFirst(ArgumentSyntax argument) =>
        argument.Parent is ArgumentListSyntax { Arguments: var all } &&
        all[0] == argument;

    private static int Line(SyntaxNode code) =>
        code.GetLocation()
            .GetLineSpan()
            .StartLinePosition.Line;
}
