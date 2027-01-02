using System.Collections;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace AspDeck.Snippers;

/// <summary>Trees that created routes make up, where a route class stands for the route it is made of.</summary>
// The routes of a group make up a tree of their own. A class that creates itself stays unknown.
public sealed class RouteTrees(CreatedRoute[] routes, ILookup<string, SyntaxNode> classBodies) : IEnumerable<RouteBranch[]>
{
    private readonly ILookup<SyntaxNode, CreatedRoute> routesByCreation = routes.ToLookup(route => route.Creation);

    public IEnumerator<RouteBranch[]> GetEnumerator() =>
        Roots()
            .Concat(routes.Where(route => route.FirstPart.Length > 0))
            .Select(route => Branch(route, []).Inner)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<CreatedRoute> Roots()
    {
        var inner =
            new HashSet<SyntaxNode>(
                routes
                    .SelectMany(route => route.Inner)
                    .Concat(routes.SelectMany(route => classBodies[route.ClassName]))
            );
        return routes.Where(route => route.FirstPart.Length == 0 && !inner.Contains(route.Creation));
    }

    private RouteBranch Branch(CreatedRoute route, string[] outerClasses) =>
        new(
            route.FirstPart,
            route.Path,
            [
                .. Inner(route, outerClasses)
                    .SelectMany(creation =>
                        routesByCreation[creation]
                            .Select(inner => Branch(inner, [.. outerClasses, route.ClassName]))
                            .DefaultIfEmpty(UnknownBranch(creation))
                    )
            ]
        );

    private IEnumerable<SyntaxNode> Inner(CreatedRoute route, string[] outerClasses) =>
        route.ClassName.Length == 0
            ? route.Inner
            : classBodies[route.ClassName]
                .Where(_ => !outerClasses.Contains(route.ClassName));

    private static RouteBranch UnknownBranch(SyntaxNode creation) => new("", creation.GetLocation(), []);
}
