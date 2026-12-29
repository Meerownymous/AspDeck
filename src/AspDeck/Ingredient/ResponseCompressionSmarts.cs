using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a compression.
/// </summary>
public static class ResponseCompressionSmarts
{
    /// <summary>
    /// Compression that works over HTTPS too.
    /// </summary>
    // A compressed answer that also repeats text of its request gives its secrets away by its length.
    public static ResponseCompression AlsoOverHttps(this ResponseCompression compression) =>
        new ResponseCompression(compression, new HttpsCompression());
}
