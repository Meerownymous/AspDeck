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
    /// Middleware that sees every request.
    /// </summary>
    BeforeFiles,

    /// <summary>
    /// Middleware that sees each request no file answers.
    /// </summary>
    BeforeLogin,

    /// <summary>
    /// Middleware that sees each request the login lets through.
    /// </summary>
    BeforeRoute,

    /// <summary>
    /// Routes that answer a request.
    /// </summary>
    Routes
}
