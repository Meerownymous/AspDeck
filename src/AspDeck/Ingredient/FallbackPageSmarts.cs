using AspDeck.Feature;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a fallback page.
/// </summary>
public static class FallbackPageSmarts
{
    /// <summary>
    /// Fallback page that leaves unknown paths below the given one at 404.
    /// </summary>
    public static FallbackPage Except(this FallbackPage page, string path) =>
        new FallbackPage(page, new ExceptedPath(path));

    /// <summary>
    /// Fallback page that answers unknown paths below the given one with the result.
    /// </summary>
    // The one result answers every request, so a stream does not do.
    public static FallbackPage Except(this FallbackPage page, string path, IResult answer) =>
        new FallbackPage(page, new ExceptedPath(path, answer));
}
