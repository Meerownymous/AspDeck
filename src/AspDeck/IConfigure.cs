using Microsoft.AspNetCore.Builder;

namespace AspDeck;

/// <summary>
/// Change to an app after it is built.
/// </summary>
public interface IConfigure
{
    /// <summary>
    /// App with the change.
    /// </summary>
    WebApplication Implement(WebApplication app);
}