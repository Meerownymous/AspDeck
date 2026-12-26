namespace AspDeck;

/// <summary>
/// Place where an ingredient acts, in the order of a request.
/// </summary>
public enum Place
{
    /// <summary>
    /// Addresses an app listens on.
    /// </summary>
    Address,

    /// <summary>
    /// Routes that answer a request.
    /// </summary>
    Routes
}
