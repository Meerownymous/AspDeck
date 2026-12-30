using AspDeck.Feature;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a fallback page.
/// </summary>
public static class FallbackPageSmarts
{
    /// <summary>
    /// Fallback page that still answers 404 to unknown paths below the given one.
    /// </summary>
    public static FallbackPage Except(this FallbackPage page, string path) =>
        new FallbackPage(page, new ExceptedPath(path));

    /// <summary>
    /// Fallback page that gives the result for unknown paths below the given one.
    /// </summary>
    // The same result answers every request, so a stream doesn't work here.
    public static FallbackPage Except(this FallbackPage page, string path, IResult answer) =>
        new FallbackPage(page, new ExceptedPath(path, answer));
}
