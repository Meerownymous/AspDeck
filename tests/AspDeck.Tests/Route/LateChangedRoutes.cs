using AspDeck.Ingredient;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes with GET /orders in a group of ASP.NET that another ingredient changes.
/// </summary>
public sealed class LateChangedRoutes(
    Func<IRoute, IRoute> groupAsRoute,
    Action<RouteGroupBuilder, RouteHandlerBuilder> change
) : IngredientEnvelope(
    Joined(groupAsRoute, change)
)
{
    /// <summary>
    /// Routes with a change of their group alone.
    /// </summary>
    public LateChangedRoutes(Func<IRoute, IRoute> groupAsRoute, Action<RouteGroupBuilder> change) : this(
        groupAsRoute,
        (group, _) => change(group)
    )
    { }

    private static JoinedIngredient Joined(
        Func<IRoute, IRoute> groupAsRoute,
        Action<RouteGroupBuilder, RouteHandlerBuilder> change
    )
    {
        var mapped = new List<(RouteGroupBuilder Group, RouteHandlerBuilder Orders)>();
        return
            new JoinedIngredient(
                new Routes(
                    groupAsRoute(
                        new AsRoute(
                            _ => { },
                            endpoints =>
                            {
                                var group = endpoints.MapGroup("");
                                mapped.Add((group, group.MapGet("/orders", () => "Green tea")));
                            }
                        )
                    )
                ),
                new AsIngredient(
                    Place.Routes,
                    _ => change(mapped[0].Group, mapped[0].Orders)
                )
            );
    }
}
