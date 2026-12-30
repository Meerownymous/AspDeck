using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a redacted log.
/// </summary>
public static class RedactedLogSmarts
{
    /// <summary>
    /// Log that writes values of one kind the way the function shows them.
    /// </summary>
    public static RedactedLog Showing<T>(this RedactedLog log, Func<T, object> valueAsShown)
        where T : notnull =>
        new RedactedLog(log, new ShownFields<T>(valueAsShown));
}
