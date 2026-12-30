namespace AspDeck.Route;

/// <summary>
/// Routes that every reader of an description can see.
/// </summary>
// It doesn't open any route.
public sealed class Described(params IRoute[] routes) : RouteEnvelope(
    new MarkedRoute(new DescriptionRule(IsForEachReader: true), routes)
);
