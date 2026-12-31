namespace AspDeck.Http;

/// <summary>
/// Smarts that limit the size of a JSON body.
/// </summary>
public static class SizeLimitedBodySmarts
{
    /// <summary>
    /// JSON body with at most the given number of bytes.
    /// </summary>
    public static IRequestValue<T> SizeLimited<T>(this JsonBody<T> body, int maxBytes) where T : notnull =>
        new SizeLimitedBody<T>(maxBytes, body);
}
