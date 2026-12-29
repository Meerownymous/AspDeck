using Microsoft.AspNetCore.Http;

namespace AspDeck;

/// <summary>
/// Rule that says which requests an app answers.
/// </summary>
public interface IRequestRule
{
    /// <summary>
    /// Whether the app answers this request.
    /// </summary>
    Task<bool> Allows(HttpContext request);
}
