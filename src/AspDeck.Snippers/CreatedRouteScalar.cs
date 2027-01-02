using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Snippers.Boilerplate;

namespace AspDeck.Snippers;

/// <summary>Route that an operation creates.</summary>
public sealed class CreatedRouteScalar(IObjectCreationOperation creation) : ScalarEnvelope<CreatedRoute>(() =>
    $"{creation.Type?.ContainingNamespace}" == "AspDeck.Route"
        ? new CreatedRoute(
            creation.Syntax,
            FirstPart(creation),
            Paths(creation)
                .Select(path => path.Syntax)
                .Append(creation.Syntax)
                .First()
                .GetLocation(),
            Inner(creation),
            ""
        )
        : new CreatedRoute(creation.Syntax, "", creation.Syntax.GetLocation(), [], $"{creation.Type?.OriginalDefinition}")
)
{
    private const string UNKNOWN_PART = "{}";

    private static IEnumerable<IOperation> Paths(IObjectCreationOperation creation) =>
        creation.Arguments
            .Where(argument => argument.Parameter is { Name: "path" or "pattern" })
            .Select(argument => argument.Value);

    private static string FirstPart(IObjectCreationOperation creation) =>
        Paths(creation)
            .Select(path =>
                path.ConstantValue.HasValue
                    ? $"{path.ConstantValue.Value}".Split(['/'], System.StringSplitOptions.RemoveEmptyEntries)
                        .Append(UNKNOWN_PART)
                        .First()
                    : UNKNOWN_PART
            ).Append("")
            .First();

    private static SyntaxNode[] Inner(IObjectCreationOperation creation) =>
        creation.Arguments
            .Where(argument => $"{argument.Parameter?.Type}" is "AspDeck.IRoute" or "AspDeck.IRoute[]")
            .SelectMany(argument => Elements(argument.Value))
            .Select(route =>
                new ExtendedRouteScalar(route)
                    .Value()
                    .Syntax
            ).ToArray();

    private static IEnumerable<IOperation> Elements(IOperation routes) =>
        routes is IArrayCreationOperation { Initializer: { } list }
            ? list.ElementValues
            : new[] { routes };
}
