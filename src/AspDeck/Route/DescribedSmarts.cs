namespace AspDeck.Route;

/// <summary>
/// Smarts that show a route in an description.
/// </summary>
public static class DescribedSmarts
{
    /// <summary>
    /// Route that every reader of an description can see.
    /// </summary>
    public static IRoute Described(this IRoute route) =>
        new Described(route);
}
