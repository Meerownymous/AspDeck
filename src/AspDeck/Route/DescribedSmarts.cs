namespace AspDeck.Route;

/// <summary>
/// Smarts that name a route in a description.
/// </summary>
public static class DescribedSmarts
{
    /// <summary>
    /// Route that a description names to each of its readers.
    /// </summary>
    public static IRoute Described(this IRoute route) =>
        new Described(route);
}
