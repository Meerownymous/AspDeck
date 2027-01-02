using System.Collections;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AspDeck.Snippers;

/// <summary>Operations around another one, from the inside out, if it belongs to an ingredient of an app.</summary>
// The ingredients are what a WebApp takes, and what a class passes to its IngredientEnvelope or RouteEnvelope.
public sealed class TopLevelParents(IOperation operation) : IEnumerable<IOperation>
{
    public IEnumerator<IOperation> GetEnumerator()
    {
        var parents =
            Parents(operation)
                .ToList();
        return parents
            .Take(parents.FindIndex(HoldsParts) + 1)
            .GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<IOperation> Parents(IOperation inner) =>
        new[] { inner.Parent }
            .OfType<IOperation>()
            .SelectMany(outer =>
                new[] { outer }
                    .Concat(Parents(outer))
            );

    private static bool HoldsParts(IOperation outer) =>
        outer switch
        {
            IObjectCreationOperation creation => $"{creation.Type}" == "AspDeck.WebApp",
            IInvocationOperation { TargetMethod: { MethodKind: MethodKind.Constructor } constructor } =>
                $"{constructor.ContainingType}" is "AspDeck.Ingredient.IngredientEnvelope" or "AspDeck.Route.RouteEnvelope",
            _ => false
        };
}
