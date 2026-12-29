using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of static files.
/// </summary>
public static class StaticFilesSmarts
{
    /// <summary>
    /// Static files that a browser keeps for the span of time if they are below the path.
    /// </summary>
    public static StaticFiles Cached(this StaticFiles files, string path, TimeSpan span) =>
        new StaticFiles(files, new CachedFiles(path, span));
}
