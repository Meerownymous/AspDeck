namespace AspDeck.Http;

/// <summary>
/// Smarts that limit the size of a request body.
/// </summary>
public static class SizeLimitedBodySmarts
{
    /// <summary>
    /// Value of a request whose body has at most the given number of bytes.
    /// </summary>
    public static IRequestValue<T> SizeLimited<T>(this IRequestValue<T> value, int maxBytes) =>
        new SizeLimitedBody<T>(maxBytes, value);
}
