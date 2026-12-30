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
    // If a compressed answer also repeats text from its request, its length can give away its secrets.
    public static ResponseCompression AlsoOverHttps(this ResponseCompression compression) =>
        new ResponseCompression(compression, new HttpsCompression());
}
