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
    /// Answers to an exception from any later place.
    /// </summary>
    OnError,

    /// <summary>
    /// Compression of each answer from any later place.
    /// </summary>
    Compression,

    /// <summary>
    /// Real address of a request that comes through a proxy.
    /// </summary>
    ReverseProxy,

    /// <summary>
    /// Answer that tells whether the app works.
    /// </summary>
    Health,

    /// <summary>
    /// Redirect of each request over HTTP.
    /// </summary>
    Https,

    /// <summary>
    /// Answer to a browser that asks whether a page of another website may call the app.
    /// </summary>
    AllowedOrigins,

    /// <summary>
    /// Middleware that sees each request that no earlier place answers.
    /// </summary>
    BeforeFiles,

    /// <summary>
    /// Files that answer a request.
    /// </summary>
    Files,

    /// <summary>
    /// Middleware that sees each request that no file answers.
    /// </summary>
    BeforeLogin,

    /// <summary>
    /// Count of each caller's requests.
    /// </summary>
    RequestLimit,

    /// <summary>
    /// Check whether a request may use its route.
    /// </summary>
    Login,

    /// <summary>
    /// Middleware that sees each request that the login lets through.
    /// </summary>
    BeforeRoute,

    /// <summary>
    /// Routes that answer a request.
    /// </summary>
    Routes
}
