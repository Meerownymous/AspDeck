using System.Collections.Concurrent;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Snippers.Boilerplate;

namespace AspDeck.Snippers;

/// <summary>Rule that routes with the same first part of their path are in one RouteGroup.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ScatteredRoutesRule() : RuleEnvelope(
    "DECK2002_ScatteredRoutes",
    "Routes with the same first part are in one group",
    "{0} routes begin with '/{1}'. Put them into one RouteGroup(\"/{1}\", …).",
    DiagnosticSeverity.Error,
    (analysis, descriptor) => analysis.RegisterCompilationStartAction(compilation => Begin(compilation, descriptor)),
    WellKnownDiagnosticTags.CompilationEnd
)
{
    private static void Begin(CompilationStartAnalysisContext compilation, DiagnosticDescriptor descriptor)
    {
        var routes = new ConcurrentBag<CreatedRoute>();
        var classBodies = new ConcurrentBag<(string ClassName, SyntaxNode Creation)>();
        compilation.RegisterOperationAction(
            context =>
            {
                foreach (var creation in
                    new[] { context.Operation }
                        .OfType<IObjectCreationOperation>()
                        .Where(IsRoute)
                )
                    routes.Add(
                        new CreatedRouteScalar(creation)
                            .Value()
                    );
            },
            OperationKind.ObjectCreation
        );
        compilation.RegisterOperationAction(
            context =>
            {
                foreach (var body in BodyOfClass(context.Operation))
                    classBodies.Add(($"{context.ContainingSymbol.ContainingType.OriginalDefinition}", body));
            },
            OperationKind.Invocation
        );
        compilation.RegisterCompilationEndAction(end =>
            {
                foreach (var part in
                    new RouteTrees(
                        [.. routes.OrderBy(route => route.Creation.SpanStart)],
                        classBodies.ToLookup(body => body.ClassName, body => body.Creation)
                    ).SelectMany(tree => new SharedParts(tree))
                        .GroupBy(part => part.SecondPath)
                        .Select(parts => parts.First())
                )
                    end.ReportDiagnostic(Diagnostic.Create(descriptor, part.SecondPath, part.Routes, part.Text));
            }
        );
    }

    private static bool IsRoute(IObjectCreationOperation creation) =>
        $"{creation.Type}" == "AspDeck.Route.Routes" ||
        new[] { creation.Type }
            .OfType<ITypeSymbol>()
            .SelectMany(route => route.AllInterfaces)
            .Any(contract => $"{contract}" == "AspDeck.IRoute");

    private static IEnumerable<SyntaxNode> BodyOfClass(IOperation call) =>
        new[] { call }
            .OfType<IInvocationOperation>()
            .Where(invocation =>
                invocation.TargetMethod is { MethodKind: MethodKind.Constructor } constructor &&
                $"{constructor.ContainingType}" == "AspDeck.Route.RouteEnvelope"
            ).SelectMany(invocation => invocation.Arguments)
            .Where(argument => $"{argument.Parameter?.Type}" == "AspDeck.IRoute")
            .Select(argument =>
                new ExtendedRouteScalar(argument.Value)
                    .Value()
                    .Syntax
            );
}
