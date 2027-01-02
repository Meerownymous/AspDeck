using System.Collections;
using System.Linq;

namespace AspDeck.Snippers;

/// <summary>Parts that several routes of a tree begin with, if a group could hold these routes without splitting another one.</summary>
public sealed class SharedParts(RouteBranch[] tree) : IEnumerable<SharedPart>
{
    public IEnumerator<SharedPart> GetEnumerator() =>
        Parts(tree)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<SharedPart> Parts(RouteBranch[] branches)
    {
        var groups =
            branches
                .GroupBy(CommonPart, System.StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Key.Length > 0 && group.Count() > 1)
                .ToArray();
        return groups
            .Select(group => group.SelectMany(Routes))
            .Select(routes =>
                new SharedPart(
                    routes.First().FirstPart,
                    routes.Count(),
                    routes.ElementAt(1).Path
                )
            ).Concat(
                branches
                    .Except(groups.SelectMany(group => group))
                    .Where(branch => branch.FirstPart.Length == 0)
                    .SelectMany(branch => Parts(branch.Inner))
            );
    }

    private static string CommonPart(RouteBranch branch) =>
        Routes(branch)
            .Select(route => route.FirstPart.Contains("{") || HoldsUnknownRoute(route) ? "" : route.FirstPart)
            .Aggregate((part, next) => part.Equals(next, System.StringComparison.OrdinalIgnoreCase) ? part : "");

    private static bool HoldsUnknownRoute(RouteBranch branch) =>
        branch.Inner
            .SelectMany(Routes)
            .Any(route => route.FirstPart.Length == 0);

    private static IEnumerable<RouteBranch> Routes(RouteBranch branch) =>
        branch.FirstPart.Length > 0 || branch.Inner.Length == 0
            ? [branch]
            : branch.Inner.SelectMany(Routes);
}
