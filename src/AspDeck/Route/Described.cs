namespace AspDeck.Route;

/// <summary>
/// Routes that a description names to each of its readers.
/// </summary>
// It opens no route.
public sealed class Described(params IRoute[] routes) : RouteEnvelope(
    new MarkedRoute(new DescriptionRule(IsForEachReader: true), routes)
);
